using System;

public sealed class LlamaServerUrl
{
    public Uri BaseUri { get; init; } = new("http://127.0.0.1:38421/");
    public LlamaServerEndpoint Endpoint { get; init; } = LlamaServerEndpoint.Completions;

    public enum LlamaServerEndpoint
    {
        Completions,
        ChatCompletions,
    }

    public Uri ToUri()
    {
        var path = Endpoint switch
        {
            LlamaServerEndpoint.Completions => "v1/completions",
            LlamaServerEndpoint.ChatCompletions => "v1/chat/completions",
            _ => "",
        };

        return new Uri(BaseUri, path);
    }

    public override string ToString() => ToUri().ToString();
}
