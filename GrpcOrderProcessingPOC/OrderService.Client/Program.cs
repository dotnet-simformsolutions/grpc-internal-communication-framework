using GrpcOrderProcessingPOC.Client.GrpcClientExamples;

const string serverAddress = "https://localhost:7064";

Console.WriteLine("=== Unary Call Example ===");
await UnaryCallExample.RunAsync(serverAddress);

Console.WriteLine("\n=== Client Streaming Example ===");
await ClientStreamingExample.RunAsync(serverAddress);

Console.WriteLine("\n=== Bidi Streaming Example ===");
await BidiStreamingExample.RunAsync(serverAddress);

Console.WriteLine("\nDone. See docs/README.md for how to try server streaming.");