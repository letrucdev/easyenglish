using EasyEnglish.Core.Ai;

namespace EasyEnglish.Core.Tests.Ai;

[TestClass]
public sealed class ProviderConfigTests
{
    [TestMethod]
    [DataRow(null)]
    [DataRow("http://localhost:11434")]
    [DataRow("http://127.0.0.1:11434")]
    [DataRow("http://[::1]:11434")]
    public void KeepsTextOnDevice_OllamaOnThisMachine_IsTrue(string? endpoint)
    {
        ProviderConfig ollama = new("row", AiProvider.Ollama, "llama3.1", endpoint is null ? null : new Uri(endpoint));

        Assert.IsTrue(ollama.KeepsTextOnDevice);
    }

    [TestMethod]
    [DataRow("http://192.168.1.20:11434")]
    [DataRow("https://my-server.example.com")]
    public void KeepsTextOnDevice_OllamaOnAnotherMachine_IsFalse(string endpoint)
    {
        ProviderConfig ollama = new("row", AiProvider.Ollama, "llama3.1", new Uri(endpoint));

        Assert.IsFalse(ollama.KeepsTextOnDevice);
    }

    [TestMethod]
    [DataRow("gemma4:cloud")]
    [DataRow("gpt-oss:120b-cloud")]
    [DataRow("GEMMA4:CLOUD")]
    public void KeepsTextOnDevice_OllamaCloudModel_IsFalse(string model)
    {
        ProviderConfig ollama = new("row", AiProvider.Ollama, model);

        Assert.IsFalse(ollama.KeepsTextOnDevice);
    }

    [TestMethod]
    public void KeepsTextOnDevice_LocalModelWhoseNameMentionsCloud_IsTrue()
    {
        ProviderConfig ollama = new("row", AiProvider.Ollama, "cloud-helper:7b");

        Assert.IsTrue(ollama.KeepsTextOnDevice);
    }

    [TestMethod]
    public void KeepsTextOnDevice_OpenAiCompatibleOnLocalhost_IsFalse()
    {
        ProviderConfig lmStudio = new("row", AiProvider.OpenAiCompatible, "local-model", new Uri("http://localhost:1234/v1"));

        Assert.IsFalse(lmStudio.KeepsTextOnDevice);
    }
}