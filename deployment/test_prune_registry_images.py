import unittest
from unittest.mock import patch

import prune_registry_images as cleanup


SERVER = "registry.azurecr.io"
REPOSITORY = "funk-workbench"


def manifest(number, tags=None):
	return {
		"digest": f"sha256:{number:064x}",
		"tags": [f"{number:040x}-1-1"] if tags is None else tags,
		"createdTime": f"2026-01-{number:02}T00:00:00Z",
	}


class RetentionTests(unittest.TestCase):
	def setUp(self):
		self.manifests = [manifest(number) for number in range(1, 10)]
		self.expected_tag = self.manifests[-1]["tags"][0]

	def candidates(self, images=()):
		return cleanup.deletion_candidates(
			self.manifests, list(images), SERVER, REPOSITORY, self.expected_tag,
		)

	def test_retains_newest_three_and_deletes_older_ci_manifests(self):
		self.assertEqual(
			{item["digest"] for item in self.manifests[:6]}, set(self.candidates()),
		)

	def test_preserves_active_digest_tag_latest_custom_and_untagged(self):
		self.manifests[0]["tags"].append("custom")
		self.manifests[1]["tags"] = []
		self.manifests[2]["tags"].append("latest")
		digest_ref = f"{SERVER}/{REPOSITORY}@{self.manifests[3]['digest']}"
		tag_ref = f"{SERVER}/{REPOSITORY}:{self.manifests[4]['tags'][0]}"
		self.assertEqual([self.manifests[5]["digest"]], self.candidates([digest_ref, tag_ref]))

	def test_missing_deployed_image_or_current_tag_fails_closed(self):
		for image in (
			f"{SERVER}/{REPOSITORY}:missing",
			f"{SERVER}/{REPOSITORY}@sha256:{99:064x}",
		):
			with self.subTest(image=image), self.assertRaises(ValueError):
				self.candidates([image])
		with self.assertRaises(ValueError):
			cleanup.deletion_candidates(self.manifests, [], SERVER, REPOSITORY, "missing")

	def test_tagless_reference_protects_latest(self):
		self.manifests[0]["tags"].append("latest")
		self.assertNotIn(self.manifests[0]["digest"], self.candidates([f"{SERVER}/{REPOSITORY}"]))

	def test_current_image_is_retained_even_when_old(self):
		self.expected_tag = self.manifests[0]["tags"][0]
		self.assertNotIn(self.manifests[0]["digest"], self.candidates())

	def test_storage_api_uses_same_retention(self):
		candidates = cleanup.deletion_candidates(
			self.manifests, [], SERVER, "funk-storage-api", self.expected_tag,
		)
		self.assertEqual({item["digest"] for item in self.manifests[:6]}, set(candidates))

	def test_unrelated_repository_not_protected(self):
		image = f"{SERVER}/other@{self.manifests[0]['digest']}"
		self.assertIn(self.manifests[0]["digest"], self.candidates([image]))

	def test_invalid_or_duplicate_metadata_fails_closed(self):
		self.manifests[0]["digest"] = "invalid"
		with self.assertRaises(ValueError):
			self.candidates()
		self.manifests[0] = manifest(1, self.manifests[1]["tags"])
		with self.assertRaises(ValueError):
			self.candidates()

	def test_collects_configured_and_active_revision_images(self):
		template = {"containers": [{"image": "configured"}]}
		revision = {"properties": {"active": True, "template": {
			"containers": [{"image": "active"}],
			"initContainers": [{"image": "init"}],
		}}}
		apps = [{"name": "app", "properties": {"template": template}}]
		with patch.object(cleanup, "az_json", side_effect=[apps, [revision]]):
			self.assertEqual(["active", "configured", "init"], cleanup.collect_images("rg"))

	def test_collection_error_does_not_get_ignored(self):
		apps = [{"name": "app", "properties": {"template": {"containers": []}}}]
		with patch.object(cleanup, "az_json", side_effect=[apps, RuntimeError("access denied")]):
			with self.assertRaises(RuntimeError):
				cleanup.collect_images("rg")


if __name__ == "__main__":
	unittest.main()