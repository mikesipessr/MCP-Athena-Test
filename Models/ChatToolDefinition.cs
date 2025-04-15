using System.Text.Json;

namespace TestToolsUse.Models
{
    public class ChatToolDefinition
    {
        /// <summary>
        /// The function name (must match your AthenaHealthService method name).
        /// </summary>
        public string FunctionName { get; set; }

        /// <summary>
        /// Human-readable description for the LLM.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// The JSON schema describing the function parameters.
        /// </summary>
        public string JsonSchema { get; set; }

        /// <summary>
        /// The actual code that will parse the JSON arguments
        /// and call the corresponding AthenaHealthService method.
        /// </summary>
        public Func<JsonElement, Task<string>> Implementation { get; set; }
    }

}
