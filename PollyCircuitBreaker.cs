using Models;
using OpenAI.Chat;
using Polly;
using Polly.CircuitBreaker;

namespace PollyCircuitBreaker
{
    /// <summary>
    /// Demonstrates the use of Polly's Circuit Breaker policy to prevent excessive failures.
    /// </summary>
    public class CircuitBreaker
    {
        /// <summary>
        /// Executes an asynchronous operation wrapped in a circuit breaker policy.
        /// </summary>
        /// <typeparam name="T">The return type of the operation.</typeparam>
        /// <param name="operation">The async function to execute.</param>
        /// <returns>An OperationResponse containing the result or error info.</returns>
        public static async Task<OperationResponse<T>> ExecuteWithPolicy<T>(Func<Task<T>> operation)
        {
            // TODO: Define or inject policy
            var circuitBreakerPolicy = Policy
                .Handle<HttpRequestException>()
                .CircuitBreakerAsync(2, TimeSpan.FromSeconds(10));

            try
            {
                // TODO: Wrap the operation in the policy
                var result = await circuitBreakerPolicy.ExecuteAsync(operation);

                // TODO: Return success
                return OperationResponse<T>.Ok(result);
            }
            catch (HttpRequestException ex)
            {
                // TODO: Log or handle
                return OperationResponse<T>.Fail($"HTTP error: {ex.Message}");
            }
            catch (BrokenCircuitException ex)
            {
                return OperationResponse<T>.Fail($"Circuit is open: {ex.Message}");
            }
            catch (Exception ex)
            {
                // Catch-all for unexpected errors
                return OperationResponse<T>.Fail($"Unexpected error: {ex.Message}");
            }
        }
        /// <summary>
        /// Implements a circuit breaker policy that temporarily stops executing requests 
        /// after a specified number of failures, allowing time for the system to recover.
        /// </summary>
        /// <remarks>
        /// - The circuit will break after **2 consecutive failures**.
        /// - Once broken, it remains open for **10 seconds**, preventing further attempts.
        /// - After 10 seconds, the circuit resets and allows new requests.
        /// </remarks>
        public async Task<OperationResponse<ChatCompletion>> LLMCircuitBreaker(ChatClient? client, List<ChatMessage> conversationMessages, ChatCompletionOptions options)
        {
            // Define a Circuit Breaker policy:
            // - If 2 consecutive HTTP request failures occur, the circuit "opens"
            // - No further requests will be attempted for 10 seconds.
            var circuitBreakerPolicy = Policy
                .Handle<HttpRequestException>()
                .CircuitBreakerAsync(2, TimeSpan.FromSeconds(10));

            // Execute the circuit breaker policy and attempt to fetch the Google homepage.
            OperationResponse<ChatCompletion> circuitBreakerResponse = await circuitBreakerPolicy.ExecuteAsync(() => RetryLLMCall.CallLLMEndpoint(client, conversationMessages, options));

            // Check if the request was successful
            if (circuitBreakerResponse.Success)
            {
                Console.WriteLine("Success: " + circuitBreakerResponse.Data);
            }
            else
            {
                Console.WriteLine("Failed to fetch data: " + string.Join(", ", circuitBreakerResponse.ErrorMessages));
            }

            return circuitBreakerResponse;
        }

        public static class RetryLLMCall
        {
            /// <summary>
            /// Makes an HTTP request to fetch the Google homepage content.
            /// Uses synchronous execution to return a response wrapped in an OperationResponse.
            /// </summary>
            /// <returns>
            /// An OperationResponse object containing the website content on success, 
            /// or an error message on failure.
            /// </returns>
            public async static Task<OperationResponse<ChatCompletion>> CallLLMEndpoint(ChatClient? client, List<ChatMessage> conversationMessages, ChatCompletionOptions options)
            {
                try
                {
                    // Make a synchronous request to fetch the Google homepage.
                    var completion = await client.CompleteChatAsync(conversationMessages, options);
                    return OperationResponse<ChatCompletion>.Ok(completion);
                }
                catch (HttpRequestException ex)
                {
                    // Return failure response with the exception message.
                    return OperationResponse<ChatCompletion>.Fail(ex.Message);
                }
            }
        }
    }

}
