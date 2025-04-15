using Azure.AI.OpenAI;
using OpenAI.Chat;
using Utils;
using System.ClientModel;
using TestToolsUse.Utils;
using TestToolsUse;
using System.Text;


// Create ChatClient
ChatClient? client = null;

AzureOpenAIClient azureClient = new(
    new Uri(Statics.AzureEndpoint),
    new ApiKeyCredential(Statics.AzureOpenAIKey));

client = azureClient.GetChatClient(Statics.IrisKey);

// Exit if no client could be created
if (client == null)
{
    ConsoleHelper.WriteToConsole("Client creation failed.");
    return;
}

// Initialize conversation message history
List<ChatMessage> conversationMessages = new();

// Create our AtenaHealthService for use in the tools
var service = new AthenaHealthService(Statics.GrantType, Statics.ClientId, Statics.ClientSecret, Statics.Scope, Statics.AccountNumber);
ChatToolsHelper chatToolsHelper = new(service);

// Retreive our tool definitions
var toolDefinitions = chatToolsHelper.CreateAllTools();

// Get all of our tools to apply to the chat completion options
var chatTools = toolDefinitions.Select(def =>
    ChatTool.CreateFunctionTool(
        def.FunctionName,
        def.Description,
        BinaryData.FromString(def.JsonSchema)
    )
).ToList();

// Create our chat completion options
ChatCompletionOptions options = new()
{
    Tools = { } // We will fill it below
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


while (true)
{
    // Get user input
    ConsoleHelper.WriteToConsole("User input:");

    StringBuilder sb = new StringBuilder();

    while (true)
    {
        string? line = Console.ReadLine();
        // If user hits ENTER on an empty line, or some sentinel like 'END'
        if (string.IsNullOrEmpty(line))
        {
            // Stop reading more lines
            break;
        }
        // Otherwise append the line
        sb.AppendLine(line);
    }

    // A good prompt for our use case would be something like:
    // "Use the following JSON to process the request: { ... }"

    string prompt = sb.ToString();

    // Add the user prompt to the conversation
    conversationMessages.Add(new UserChatMessage(prompt));
    Console.WriteLine();


    // Keep calling the model until it no longer asks for a tool
    while (true)
    {
        // Send the prompt to the chat client and await a response
        var completion = await client.CompleteChatAsync(conversationMessages, options);

        if (completion?.Value == null)
        {
            Console.WriteLine("No response from model.");
            break;
        }

        var finishReason = completion.Value.FinishReason;

        // Handle different completion reasons
        if (finishReason == ChatFinishReason.Stop)
        {
            ConsoleHelper.WriteToConsole($"Response:");
            ConsoleHelper.WriteToConsole(completion.Value.Content[0].Text);
            Console.WriteLine();
            break;
        }
        else if (completion.Value?.FinishReason == ChatFinishReason.ToolCalls)
        {
            conversationMessages.Add(new AssistantChatMessage(completion));

            foreach (ChatToolCall toolCall in completion.Value.ToolCalls)
            {
                string chatToolOutput = await chatToolsHelper.HandleToolCallAsync(toolCall, functionMap);

                conversationMessages.Add(new ToolChatMessage(toolCall.Id, chatToolOutput));
            }

            continue;
        }
        else
        {
            // Some other finish reason or fallback.
            break;
        }

        Console.WriteLine();
    }
}
