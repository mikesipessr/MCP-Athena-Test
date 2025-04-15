using Azure.AI.OpenAI;
using OpenAI.Chat;
using Utils;
using System.ClientModel;
using System.Text.Json;
using TestToolsUse.Utils;
using TestToolsUse;

string ClientId = "0oasn1lndhqROcmL2297";
string ClientSecret = "TEKxtKbrTwKlLJQmsYpzvKEBhRmLQKEzzRIYta4p87FAdj8AD1qwvKi702B21IgK";
string Scope = "athena/service/Athenanet.MDP.*";
string AccountNumber = "19591234";
string GrantType = "client_credentials";

// Show header
ConsoleHelper.ShowHeader();

// Create ChatClient
ChatClient? client = null;

string azureEndpoint = "https://iris-prod-manual-backup-2-open-ai.openai.azure.com/";

string azureOpenAIKey = "65b7dd53252649e4af1cf0775864f826";

string azureDeploymentName = "iris-gtp-4-omni-128k";

AzureOpenAIClient azureClient = new(
    new Uri(azureEndpoint),
    new ApiKeyCredential(azureOpenAIKey));

client = azureClient.GetChatClient(azureDeploymentName);

// Exit if no client could be created
if (client == null)
{
    ConsoleHelper.WriteToConsole("Client creation failed.");
    return;
}

// Show the header
ConsoleHelper.ShowHeader();

// Initialize conversation message history
List<ChatMessage> conversationMessages = new();

// Define a tool for retrieving patient information
ChatTool getPatientTool = ChatTool.CreateFunctionTool(
    nameof(AthenaHealthService.GetPatientRecordAsync),
    "Get a patient by ID.",
    BinaryData.FromString(
        @"
            {
              ""type"": ""object"",
              ""properties"": {
                ""patientId"": {
                  ""type"": ""string"",
                  ""description"": ""The ID of the patient""
                }
              },
              ""required"": [""patientId""]
            }
        ")
);

// Define a tool for retrieving patient information
ChatTool getLabsTool = ChatTool.CreateFunctionTool(
    nameof(AthenaHealthService.GetPatientLabResultsAsync),
    "Get a patient's lab results by ID.",
    BinaryData.FromString(
        @"
            {
              ""type"": ""object"",
              ""properties"": {
                ""patientId"": {
                  ""type"": ""string"",
                  ""description"": ""The ID of the patient""
                }
              },
              ""required"": [""patientId""]
            }
        ")
);

// Define a tool for retrieving patient meds information
ChatTool getMedsTool = ChatTool.CreateFunctionTool(
    nameof(AthenaHealthService.GetPatientMedicationsAsync),
    "Get a patient's medications by ID.",
    BinaryData.FromString(
        @"
            {
              ""type"": ""object"",
              ""properties"": {
                ""patientId"": {
                  ""type"": ""string"",
                  ""description"": ""The ID of the patient""
                }
              },
              ""required"": [""patientId""]
            }
        ")
);

// Define a tool for retrieving patient appointments
ChatTool getAppointmentTool = ChatTool.CreateFunctionTool(
    nameof(AthenaHealthService.GetPatientsBookedAppointmentsResultsAsync),
    "Get a patient's appointments by ID.",
    BinaryData.FromString(
        @"
            {
              ""type"": ""object"",
              ""properties"": {
                ""patientId"": {
                  ""type"": ""string"",
                  ""description"": ""The ID of the patient""
                }
              },
              ""required"": [""patientId""]
            }
        ")
);

// Define a tool for updating an appointment note
ChatTool updateAppointmentNoteTool = ChatTool.CreateFunctionTool(
    nameof(AthenaHealthService.UpdateAppointmentNoteAsync),
    "Updates an appointment note for a given appointment ID and note ID.",
    BinaryData.FromString(
        @"
            {
              ""type"": ""object"",
              ""properties"": {
                ""appointmentId"": {
                  ""type"": ""integer"",
                  ""description"": ""The ID of the appointment""
                },
                ""noteId"": {
                  ""type"": ""integer"",
                  ""description"": ""The ID of the note""
                },
                ""noteText"": {
                  ""type"": ""string"",
                  ""description"": ""The new note text""
                },
                ""displayOnSchedule"": {
                  ""type"": ""boolean"",
                  ""description"": ""Whether the note should display on the schedule""
                }
              },
              ""required"": [""appointmentId"", ""noteId"", ""noteText"", ""displayOnSchedule""]
            }
        ")
);


// Configure the chat completion options
ChatCompletionOptions options = new()
{
    Tools = 
    { 
        getPatientTool, 
        getLabsTool, 
        getMedsTool, 
        getAppointmentTool,
        updateAppointmentNoteTool
    }
};

while (true)
{
    // Get user input
    ConsoleHelper.WriteToConsole("[green]User:[/]");
    //string? prompt = Console.ReadLine();
    //while (prompt == null)
    //{
        string prompt = "Use the following JSON to process the request: {\r\n  \"MedicationReconciliationSOP\": {\r\n    \"sections\": [\r\n      {\r\n        \"id\": \"1\",\r\n        \"title\": \"Gathering Data\",\r\n        \"objective\": \"Collect all necessary patient data required including patient by id of 27233.\",\r\n        \"actions\": [\r\n          {\r\n            \"id\": \"1.1\",\r\n            \"title\": \"Get Patient  by id\",\r\n            \"description\": \"Gather patient  information\",\r\n            \"dataRequirements\": [\r\n              \"Patient Id\"\r\n            ],\r\n            \"successCriteria\": \"All patient information is collected.\",\r\n            \"failurePath\": \"Human Intervention Required\"\r\n          },\r\n          {\r\n            \"id\": \"1.2\",\r\n            \"title\": \"Get Patient's medication using the patients id\",\r\n            \"description\": \"Gather the patient's medication details\",\r\n            \"dataRequirements\": [\r\n              \"Patient Id\"\r\n            ],\r\n            \"successCriteria\": \"Patient may or may not have medications\",\r\n            \"failurePath\": \"Human Intervention Required\"\r\n          },\r\n          {\r\n            \"id\": \"1.3\",\r\n            \"title\": \"Get patient's lab results using the patient id\",\r\n            \"description\": \"Gather the patient's lab results by patient id\",\r\n            \"dataRequirements\": [\r\n              \"Patient Id\"\r\n            ],\r\n            \"successCriteria\": \"Patient may or may not have lab results\"\r\n          },\r\n          {\r\n            \"id\": \"1.4\",\r\n            \"title\": \"Get patient's appointments using the patient id\",\r\n            \"description\": \"Gather information regarding the patient's appointments\",\r\n            \"dataRequirements\": [\r\n              \"Patient Id\"\r\n            ],\r\n            \"successCriteria\": \"One or more appointments have been found with notes\",\r\n            \"nextStep\": \"Proceed to Step 2 (ID 2). Update Patient's Note\"\r\n          }\r\n        ]\r\n      },\r\n      {\r\n        \"id\": \"2\",\r\n        \"title\": \"Update Patient's Note\",\r\n        \"objective\": \"Update the appointment note for the patient\",\r\n        \"actions\": [\r\n          {\r\n            \"id\": \"2.1\",\r\n            \"title\": \"Update the patient's appointment note\",\r\n            \"description\": \"If the patient has any appointments, update the first note to say 'JSON Test Successful'\",\r\n            \"dataRequirements\": [\r\n              \"Appointment ID\",\r\n              \"Note Id\",\r\n              \"Note Text\",\r\n              \"Display On Schedule\"\r\n            ],\r\n            \"failurePath\": \"Human Intervention Required\",\r\n            \"successCriteria\": \"The appointment note has successfully been updated\",\r\n            \"nextStep\": \"Signal to the user that the note has successfully been updated\"\r\n          }\r\n        ]\r\n      }\r\n    ]\r\n  }\r\n} ";
        //prompt = Console.ReadLine();
    //}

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
            ConsoleHelper.WriteToConsole($"[green]Copilot:[/]");
            ConsoleHelper.WriteToConsole(completion.Value.Content[0].Text);
            Console.WriteLine();
            break;
        }
        else if (completion.Value?.FinishReason == ChatFinishReason.ToolCalls)
        {
            // Handle tool call (e.g., OpenWeatherMap function)
            ChatToolCall toolCall = completion.Value.ToolCalls[0];
            string chatToolOutput = await HandleToolCallAsync(toolCall);

            conversationMessages.Add(
                new FunctionChatMessage(toolCall.FunctionName, chatToolOutput)
            );

            continue;
        }
        else
        {
            // Some other finish reason or fallback.
            break;
        }

        Console.WriteLine();
}

/// <summary>
///     Handles tool calls, specifically the OpenWeatherMap API call.
/// </summary>
/// <param name="toolCall">The tool call to handle.</param>
/// <returns>The result of the tool call.</returns>
async Task<string> HandleToolCallAsync(ChatToolCall toolCall)
{
            // Validate and parse the JSON arguments for the city parameter
            try
            {
                using JsonDocument argumentsDocument =
                    JsonDocument.Parse(toolCall.FunctionArguments);

                switch (toolCall.FunctionName)
                {
                    case nameof(AthenaHealthService.GetPatientRecordAsync):
                        if (argumentsDocument.RootElement.TryGetProperty("patientId", out var patientIdElement))
                        {
                            var patientId = patientIdElement.GetString();
                            if (!string.IsNullOrEmpty(patientId))
                            {
                                var service = new AthenaHealthService(GrantType, ClientId, ClientSecret, Scope, AccountNumber);
                                return await service.GetPatientRecordAsync(patientId);
                            }
                        }
                        return "Invalid or missing patientId.";

                    case nameof(AthenaHealthService.GetPatientLabResultsAsync):
                        if (argumentsDocument.RootElement.TryGetProperty("patientId", out var patientLabIdElement))
                        {
                            var patientId = patientLabIdElement.GetString();
                            if (!string.IsNullOrEmpty(patientId))
                            {
                                var service = new AthenaHealthService(GrantType, ClientId, ClientSecret, Scope, AccountNumber);
                                return await service.GetPatientLabResultsAsync(patientId);
                            }
                        }
                        return "Invalid or missing patientId.";

                    case nameof(AthenaHealthService.GetPatientMedicationsAsync):
                        if (argumentsDocument.RootElement.TryGetProperty("patientId", out var patientMedsIdElement))
                        {
                            var patientId = patientMedsIdElement.GetString();
                            if (!string.IsNullOrEmpty(patientId))
                            {
                                var service = new AthenaHealthService(GrantType, ClientId, ClientSecret, Scope, AccountNumber);
                                return await service.GetPatientMedicationsAsync(patientId);
                            }
                        }
                        return "Invalid or missing patientId.";

                    case nameof(AthenaHealthService.GetPatientsBookedAppointmentsResultsAsync):
                        if (argumentsDocument.RootElement.TryGetProperty("patientId", out var patientAppIdElement))
                        {
                            var patientId = patientAppIdElement.GetString();
                            if (!string.IsNullOrEmpty(patientId))
                            {
                                var service = new AthenaHealthService(GrantType, ClientId, ClientSecret, Scope, AccountNumber);
                                return await service.GetPatientsBookedAppointmentsResultsAsync(patientId);
                            }
                        }
                        return "Invalid or missing patientId.";

                    case nameof(AthenaHealthService.UpdateAppointmentNoteAsync):
                        if (argumentsDocument.RootElement.TryGetProperty("appointmentId", out var appointmentIdElement) &&
                            argumentsDocument.RootElement.TryGetProperty("noteId", out var noteIdElement) &&
                            argumentsDocument.RootElement.TryGetProperty("noteText", out var noteTextElement) &&
                            argumentsDocument.RootElement.TryGetProperty("displayOnSchedule", out var displayOnScheduleElement))
                        {
                            var appointmentId = appointmentIdElement.GetInt32();
                            var noteId = noteIdElement.GetInt32();
                            var noteText = noteTextElement.GetString();
                            var displayOnSchedule = displayOnScheduleElement.GetBoolean();
                            if (appointmentId > 0 && noteId > 0 && !string.IsNullOrEmpty(noteText))
                            {
                                var service = new AthenaHealthService(GrantType, ClientId, ClientSecret, Scope, AccountNumber);
                                return await service.UpdateAppointmentNoteAsync(appointmentId, noteId, noteText, displayOnSchedule);
                            }
                        }
                        return "Invalid or missing parameters for updating appointment note.";

                    default:
                        return $"Unknown function call: {toolCall.FunctionName}";

            }


        }
            catch (JsonException ex)
            {
                // Handle JSON parsing errors
                return $"Error parsing JSON: {ex.Message}";
            }

            // If we reach here, the function name is unknown.
            return $"Unknown function call: {toolCall.FunctionName}";
        }
}
