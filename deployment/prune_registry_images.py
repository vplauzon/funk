import argparse
import json
import re
import subprocess
import sys


DIGEST = re.compile(r"sha256:[0-9a-f]{64}\Z")
CI_TAG = re.compile(r"[0-9a-f]{40}(?:-[0-9]+-[0-9]+)?\Z")
REPOSITORIES = {"funk-workbench", "funk-storage-api"}


def az_json(*arguments):
	result = subprocess.run(
		["az", *arguments, "--output", "json"],
		check=True,
		capture_output=True,
		text=True,
	)
	return json.loads(result.stdout)


def template_images(template):
	if not isinstance(template, dict):
		raise ValueError("Missing Container App template")
	for key in ("containers", "initContainers"):
		containers = template.get(key) or []
		if not isinstance(containers, list):
			raise ValueError("Invalid Container App containers")
		for container in containers:
			image = container.get("image")
			if not isinstance(image, str) or not image:
				raise ValueError("Container has no image")
			yield image


def collect_images(resource_group):
	apps = az_json("containerapp", "list", "--resource-group", resource_group)
	if not isinstance(apps, list):
		raise ValueError("Invalid Container App list")
	images = set()
	for app in apps:
		name = app["name"]
		images.update(template_images(app["properties"]["template"]))
		revisions = az_json(
			"containerapp", "revision", "list", "--resource-group", resource_group,
			"--name", name,
		)
		if not isinstance(revisions, list):
			raise ValueError("Invalid Container App revision list")
		for revision in revisions:
			properties = revision["properties"]
			if properties.get("active") is not True:
				raise ValueError("Unexpected inactive or invalid revision")
			images.update(template_images(properties["template"]))
	return sorted(images)


def deletion_candidates(manifests, images, server, repository, expected_tag):
	if repository not in REPOSITORIES:
		raise ValueError("Unexpected repository")
	if not isinstance(manifests, list) or not isinstance(images, list):
		raise ValueError("Invalid manifest or image list")
	by_digest = {}
	by_tag = {}
	for manifest in manifests:
		digest = manifest["digest"]
		tags = manifest.get("tags") or []
		created = manifest.get("createdTime")
		if not DIGEST.fullmatch(digest) or not isinstance(tags, list):
			raise ValueError("Invalid manifest metadata")
		if tags and (not isinstance(created, str) or not created):
			raise ValueError("Missing manifest creation time")
		if digest in by_digest or any(not isinstance(tag, str) for tag in tags):
			raise ValueError("Duplicate digest or invalid tag")
		by_digest[digest] = manifest
		for tag in tags:
			if tag in by_tag:
				raise ValueError("Duplicate registry tag")
			by_tag[tag] = digest

	if expected_tag not in by_tag:
		raise ValueError("Newly published image is missing from registry metadata")
	protected = {by_tag[expected_tag]}
	prefix = f"{server}/{repository}"
	for image in images:
		if not isinstance(image, str):
			raise ValueError("Invalid deployed image")
		if image.startswith(prefix + "@"):
			digest = image[len(prefix) + 1:]
			if not DIGEST.fullmatch(digest) or digest not in by_digest:
				raise ValueError(f"Deployed image not found in registry: {image}")
			protected.add(digest)
		elif image == prefix or image.startswith(prefix + ":"):
			tag = "latest" if image == prefix else image[len(prefix) + 1:]
			if tag not in by_tag:
				raise ValueError(f"Deployed image tag not found in registry: {image}")
			protected.add(by_tag[tag])

	if "latest" in by_tag:
		protected.add(by_tag["latest"])
	tagged = [manifest for manifest in manifests if manifest.get("tags")]
	tagged.sort(key=lambda manifest: manifest["createdTime"], reverse=True)
	protected.update(manifest["digest"] for manifest in tagged[:3])
	return [
		manifest["digest"]
		for manifest in tagged
		if manifest["digest"] not in protected
		and all(CI_TAG.fullmatch(tag) for tag in manifest["tags"])
	]


def main():
	parser = argparse.ArgumentParser()
	parser.add_argument("action", choices=("collect", "prune"))
	parser.add_argument("--resource-group")
	parser.add_argument("--images-file", required=True)
	parser.add_argument("--registry")
	parser.add_argument("--repository", choices=sorted(REPOSITORIES))
	parser.add_argument("--expected-tag")
	args = parser.parse_args()

	if args.action == "collect":
		if not args.resource_group:
			parser.error("collect requires --resource-group")
		images = collect_images(args.resource_group)
		with open(args.images_file, "w", encoding="utf-8") as file:
			json.dump(images, file)
		print(f"Collected {len(images)} configured and active container images.")
		return

	if not args.registry or not args.repository or not args.expected_tag:
		parser.error("prune requires --registry, --repository, and --expected-tag")
	with open(args.images_file, encoding="utf-8") as file:
		images = json.load(file)
	server = az_json("acr", "show", "--name", args.registry)["loginServer"]
	manifests = az_json(
		"acr", "manifest", "list-metadata", "--registry", args.registry,
		"--name", args.repository,
	)
	candidates = deletion_candidates(
		manifests, images, server, args.repository, args.expected_tag,
	)
	for digest in candidates:
		print(f"Deleting {args.repository}@{digest}", flush=True)
		subprocess.run(
			["az", "acr", "repository", "delete", "--name", args.registry,
			 "--image", f"{args.repository}@{digest}", "--yes"],
			check=True,
		)
	print(f"Deleted {len(candidates)} old manifests from {args.repository}.")


if __name__ == "__main__":
	try:
		main()
	except (ValueError, KeyError, json.JSONDecodeError, subprocess.CalledProcessError) as error:
		print(f"Registry cleanup failed: {error}", file=sys.stderr)
		if isinstance(error, subprocess.CalledProcessError) and error.stderr:
			print(error.stderr, file=sys.stderr)
		sys.exit(1)