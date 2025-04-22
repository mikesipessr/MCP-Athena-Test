using Azure.AI.OpenAI;
using OpenAI.Chat;
using Utils;
using System.ClientModel;
using TestToolsUse.Utils;
using TestToolsUse;
using System.Text;
using PollyCircuitBreaker;

ChatClient? client = null;

AzureOpenAIClient azureClient = new(
    new Uri(Statics.AzureEndpoint),
    new ApiKeyCredential(Statics.AzureOpenAIKey));

client = azureClient.GetChatClient(Statics.IrisKey);

if (client == null)
{
    ConsoleHelper.WriteToConsole("Client creation failed.");
    return;
}

List<ChatMessage> conversationMessages = new();

var service = new AthenaHealthService(Statics.GrantType, Statics.ClientId, Statics.ClientSecret, Statics.Scope, Statics.AccountNumber);
ChatToolsHelper chatToolsHelper = new(service);

// Retreive our tool definitions
var toolDefinitions = chatToolsHelper.CreateAllTools();

var chatTools = toolDefinitions.Select(def =>
    ChatTool.CreateFunctionTool(
        def.FunctionName,
        def.Description,
        BinaryData.FromString(def.JsonSchema)
    )
).ToList();

ChatCompletionOptions options = new()
{
    Tools = { }
};
foreach (var tool in chatTools)
{
    options.Tools.Add(tool);
}

// Map functionName => Implementation callback
var functionMap = toolDefinitions.ToDictionary(
    d => d.FunctionName,
    d => d.Implementation
);

var LLMCircuitBreaker = new CircuitBreaker();

while (true)
{
    ConsoleHelper.WriteToConsole("User input:");

    StringBuilder sb = new StringBuilder();

    while (true)
    {
        string? line = Console.ReadLine();

        // If user hits ENTER on an empty line, or some sentinel like 'END'
        if (string.IsNullOrEmpty(line))
        {
            break;
        }
        sb.AppendLine(line);
    }


    string prompt = sb.ToString();

    conversationMessages.Add(new UserChatMessage(prompt));
    Console.WriteLine();

    while (true)
    {
        // Send the prompt to the chat client through the circuit breaker and await a response
        var res = await LLMCircuitBreaker.LLMCircuitBreaker(client, conversationMessages, options);

        if (res.Success)
        {
            if (res.Data == null)
            {
                Console.WriteLine("No response from model.");
                break;
            }

            var finishReason = res.Data.FinishReason;

            if (finishReason == ChatFinishReason.Stop)
            {
                ConsoleHelper.WriteToConsole($"Response:");
                ConsoleHelper.WriteToConsole(res.Data.Content[0].Text);
                Console.WriteLine();
                break;
            }
            else if(finishReason == ChatFinishReason.ToolCalls)
            {
                conversationMessages.Add(new AssistantChatMessage(res.Data));

                foreach (ChatToolCall toolCall in res.Data.ToolCalls)
                {
                    string chatToolOutput = await chatToolsHelper.HandleToolCallAsync(toolCall, functionMap);

                    conversationMessages.Add(new ToolChatMessage(toolCall.Id, chatToolOutput));
                }

                continue;
            }
            else
            {
                break;
            }
        }
    }
}
