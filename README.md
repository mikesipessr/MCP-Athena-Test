# ChatTools - AthenaHealth AI Assistant

A .NET 8 console application that uses Azure OpenAI function calling (tool use) to query and update patient data in the AthenaHealth EHR system through natural language conversation.

## How It Works

The application runs a multi-turn chat loop where:

1. The user types a natural language question or command
2. Azure OpenAI decides whether to call one or more AthenaHealth API functions
3. Results are fed back to the model, which generates a human-readable response

All API calls are wrapped in a Polly circuit breaker for fault tolerance.

```
User Input → Azure OpenAI → Tool Call(s) → AthenaHealth API → Response
```

## Available Tools

| Tool | Description |
|------|-------------|
| `GetPatientRecordAsync` | Patient demographics and insurance info |
| `GetPatientLabResultsAsync` | Lab test results |
| `GetPatientMedicationsAsync` | Current medications |
| `GetPatientsBookedAppointmentsResultsAsync` | Scheduled appointments |
| `UpdateAppointmentNoteAsync` | Update appointment notes |

## Project Structure

```
TestToolsUse/
├── Program.cs                  # Entry point and conversation loop
├── AthenaHealthService.cs      # AthenaHealth API client with OAuth
├── PollyCircuitBreaker.cs      # Circuit breaker wrapper (Polly)
├── Models/
│   ├── ChatToolDefinition.cs   # Tool metadata + implementation binding
│   ├── OperationResponse.cs    # Generic result wrapper
│   └── TokenResponse.cs        # OAuth token model
└── Utils/
    ├── ChatToolsHelper.cs      # Tool definitions and dispatch
    ├── ConsoleHelper.cs        # Console UI helpers (Spectre.Console)
    └── Statics.cs              # Configuration constants
```

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Azure OpenAI resource with a deployed chat model
- AthenaHealth API credentials (client ID, client secret, account number)

## Configuration

Update `Utils/Statics.cs` with your credentials:

- **Azure OpenAI** - endpoint, API key, and deployment name
- **AthenaHealth** - client ID, client secret, account number, and OAuth scope

## Running

```bash
dotnet run
```

Type your question at the prompt and press Enter twice (empty line) to submit. The model will call the appropriate AthenaHealth APIs and return a conversational response.

## Dependencies

| Package | Purpose |
|---------|---------|
| [Azure.AI.OpenAI](https://www.nuget.org/packages/Azure.AI.OpenAI) | Azure OpenAI SDK (chat completions + function calling) |
| [Newtonsoft.Json](https://www.nuget.org/packages/Newtonsoft.Json) | JSON serialization |
| [Polly](https://www.nuget.org/packages/Polly) | Resilience / circuit breaker |
| [Spectre.Console](https://www.nuget.org/packages/Spectre.Console) | Formatted console output |
