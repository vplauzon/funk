using System.Threading;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Funk.StorageApi
{
    internal static class HelloWorldEndpoints
    {
        public static void MapHelloWorld(this WebApplication app)
        {
            app
                .MapGet("/", GetHelloWorld)
                .WithName("GetHelloWorld")
                .WithSummary("Return a hello-world message")
                .WithDescription("Returns a placeholder greeting from the storage API.");
        }

        private static ContentHttpResult GetHelloWorld(CancellationToken cancellationToken)
        {
            return TypedResults.Text("Hello world!");
        }
    }
}