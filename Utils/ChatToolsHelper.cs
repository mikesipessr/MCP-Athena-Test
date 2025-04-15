using OpenAI.Chat;
using System.Text.Json;
using TestToolsUse.Models;

namespace TestToolsUse.Utils
{
    public class ChatToolsHelper
    {
        private readonly AthenaHealthService _service;

        public ChatToolsHelper(AthenaHealthService service)
        {
            _service = service;
        }

        public List<ChatToolDefinition> CreateAllTools()
        {
            return new List<ChatToolDefinition>
            {
                CreateGetPatientTool(),
                CreateGetPatientLabResultsTool(),
                CreateGetPatientMedicationsTool(),
                CreateGetPatientBookedAppointmentsTool(),
                CreateUpdateAppointmentNoteAsync()
            };
        }

        public ChatToolDefinition CreateGetPatientTool()
        {
            return new ChatToolDefinition
            {
                FunctionName = nameof(AthenaHealthService.GetPatientRecordAsync),
                Description = "Retrieve patient information by ID.",
                JsonSchema =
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
                ",
                Implementation = async root =>
                {
                    if (root.TryGetProperty("patientId", out var patientIdElement))
                    {
                        var patientId = patientIdElement.GetString();
                        if (!string.IsNullOrEmpty(patientId))
                        {
                            return await _service.GetPatientRecordAsync(patientId);
                        }
                    }
                    return "Invalid or missing patientId.";
                }
            };
        }

        public ChatToolDefinition CreateGetPatientLabResultsTool()
        {
            return new ChatToolDefinition
            {
                FunctionName = nameof(AthenaHealthService.GetPatientLabResultsAsync),
                Description = "Retrieve lab results for a patient by ID.",
                JsonSchema =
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
                ",
                Implementation = async root =>
                {
                    if (root.TryGetProperty("patientId", out var patientIdElement))
                    {
                        var patientId = patientIdElement.GetString();
                        if (!string.IsNullOrEmpty(patientId))
                        {
                            return await _service.GetPatientLabResultsAsync(patientId);
                        }
                    }
                    return "Invalid or missing patientId.";
                }
            };
        }

        public ChatToolDefinition CreateGetPatientMedicationsTool()
        {
            return new ChatToolDefinition
            {
                FunctionName = nameof(AthenaHealthService.GetPatientMedicationsAsync),
                Description = "Retrieve medications for a patient by ID.",
                JsonSchema =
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
                ",
                Implementation = async root =>
                {
                    if (root.TryGetProperty("patientId", out var patientIdElement))
                    {
                        var patientId = patientIdElement.GetString();
                        if (!string.IsNullOrEmpty(patientId))
                        {
                            return await _service.GetPatientMedicationsAsync(patientId);
                        }
                    }
                    return "Invalid or missing patientId.";
                }
            };
        }

        public ChatToolDefinition CreateGetPatientBookedAppointmentsTool()
        {
            return new ChatToolDefinition
            {
                FunctionName = nameof(AthenaHealthService.GetPatientsBookedAppointmentsResultsAsync),
                Description = "Retrieve appointments for a patient by ID.",
                JsonSchema =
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
                ",
                Implementation = async root =>
                {
                    if (root.TryGetProperty("patientId", out var patientIdElement))
                    {
                        var patientId = patientIdElement.GetString();
                        if (!string.IsNullOrEmpty(patientId))
                        {
                            return await _service.GetPatientsBookedAppointmentsResultsAsync(patientId);
                        }
                    }
                    return "Invalid or missing patientId.";
                }
            };
        }

        public ChatToolDefinition CreateUpdateAppointmentNoteAsync()
        {
            return new ChatToolDefinition
            {
                FunctionName = nameof(AthenaHealthService.UpdateAppointmentNoteAsync),
                Description = "Update the appointment note for a patient.",
                JsonSchema =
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
                ",
                Implementation = async root =>
                {
                    if (root.TryGetProperty("appointmentId", out var appointmentIdElement) &&
                        root.TryGetProperty("noteId", out var noteIdElement) &&
                        root.TryGetProperty("noteText", out var noteTextElement) &&
                        root.TryGetProperty("displayOnSchedule", out var displayOnScheduleElement))
                    {
                        var appointmentId = appointmentIdElement.GetInt32();
                        var noteId = noteIdElement.GetInt32();
                        var noteText = noteTextElement.GetString();
                        var displayOnSchedule = displayOnScheduleElement.GetBoolean();
                        if (appointmentId > 0 && noteId > 0 && !string.IsNullOrEmpty(noteText))
                        {
                            return await _service.UpdateAppointmentNoteAsync(appointmentId, noteId, noteText, displayOnSchedule);
                        }
                    }
                    return "Invalid or missing fields.";
                }
            };
        }

        /// <summary>
        ///  Handles tool calls
        /// </summary>
        /// <param name="toolCall">The tool call to handle.</param>
        /// <returns>The result of the tool call.</returns>
        public async Task<string> HandleToolCallAsync(ChatToolCall toolCall, Dictionary<string, Func<JsonElement, Task<string>>> functionMap)
        {
            try
            {
                using JsonDocument argumentsDocument =
                      JsonDocument.Parse(toolCall.FunctionArguments);

                if (functionMap.TryGetValue(toolCall.FunctionName, out var impl))
                {
                    // We found a matching definition; call it
                    return await impl(argumentsDocument.RootElement);
                }
                else
                {
                    return $"Unknown function call: {toolCall.FunctionName}";
                }
            }
            catch (JsonException ex)
            {
                // Handle JSON parsing errors
                return $"Error parsing JSON: {ex.Message}";
            }
        }
    }

}
