using System.Net.Http.Headers;
using Newtonsoft.Json;
using TestToolsUse.Models;

namespace TestToolsUse
{
    public class AthenaHealthService
    {
        // Fields to hold configuration values.
        private readonly string _grantType;
        private readonly string _clientId;
        private readonly string _clientSecret;
        private readonly string _scope;
        private readonly string _accountNumber;

        private readonly HttpClient _httpClient;

        private TokenResponse _cachedToken;
        private DateTime _cachedTokenExpiresUtc;

        public AthenaHealthService(string grantType, string clientId, string clientSecret, string scope, string accountNumber)
        {
            _grantType = grantType;
            _clientId = clientId;
            _clientSecret = clientSecret;
            _scope = scope;
            _accountNumber = accountNumber;
            _httpClient = new HttpClient();
        }

        // Method to get the OAuth token.
        private async Task<TokenResponse> GetOAuthTokenAsync()
        {
            // If we already have a token and it hasn't expired yet, return it
            if (_cachedToken != null && DateTime.UtcNow < _cachedTokenExpiresUtc)
            {
                return _cachedToken;
            }

            string tokenUrl = "https://api.preview.platform.athenahealth.com/oauth2/v1/token";
            var formContent = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                { "grant_type", _grantType },
                { "scope", _scope },
                { "client_id", _clientId },
                { "client_secret", _clientSecret }
            });

            HttpResponseMessage response = await _httpClient.PostAsync(tokenUrl, formContent);

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"Error retrieving token: {response.StatusCode} - {response.ReasonPhrase}");
            }

            string content = await response.Content.ReadAsStringAsync();
            TokenResponse tokenResponse = JsonConvert.DeserializeObject<TokenResponse>(content);

            // Cache the token
            _cachedToken = tokenResponse;

            // If 'expires_in' is present, store the calculated expiry time 
            if (tokenResponse.ExpiresIn > 0)
            {
                _cachedTokenExpiresUtc = DateTime.UtcNow.AddSeconds(tokenResponse.ExpiresIn - 60);
                // Subtract 60 so we refresh a bit before official expiry 
                // (prevents edge-case requests right when the token expires).
            }
            else
            {
                // fallback: if no 'expires_in', pick a default or keep it indefinite
                _cachedTokenExpiresUtc = DateTime.UtcNow.AddMinutes(30);
            }

            return _cachedToken;
        }

        /// <summary>
        /// Generic helper method that retrieves the JSON response from a GET call.
        /// It handles OAuth token retrieval and sets the authentication header.
        /// </summary>
        /// <param name="url">The target URL for the GET request.</param>
        /// <returns>The JSON response as a string.</returns>
        private async Task<string> GetJsonAsync(string url)
        {
            // Get the OAuth token.
            TokenResponse tokenResponse = await GetOAuthTokenAsync();

            // Set the Bearer token.
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", tokenResponse.AccessToken);

            // Issue the GET request.
            HttpResponseMessage response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"Error retrieving data from {url}: {response.StatusCode} - {response.ReasonPhrase}");
            }

            // Return the raw JSON.
            return await response.Content.ReadAsStringAsync();
        }

        /// <summary>
        /// Helper method to send a PUT request with a JSON body and return the JSON response.
        /// </summary>
        private async Task<string> PutJsonAsync(string url, string notetext, string displayonschedule)
        {
            // Get the OAuth token.
            TokenResponse tokenResponse = await GetOAuthTokenAsync();

            var request = new HttpRequestMessage(HttpMethod.Put, url);
            // Set the Bearer token.
            request.Headers.Add("Authorization", "Bearer " + tokenResponse.AccessToken);


            var collection = new List<KeyValuePair<string, string>>();
            collection.Add(new("notetext", notetext));
            collection.Add(new("displayonschedule", displayonschedule));
            var content = new FormUrlEncodedContent(collection);
            request.Content = content;

            var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"Error updating data on {url}: {response.StatusCode} - {response.ReasonPhrase}");
            }

            // Return the raw JSON response.
            return await response.Content.ReadAsStringAsync();
        }

        // Method to get the patient record by patient ID.
        public async Task<string> GetPatientRecordAsync(string patientId)
        {
            string patientUrl = $"https://api.preview.platform.athenahealth.com/v1/{_accountNumber}/patients/{patientId}?showlocalpatientid=true&showinsurance=true";
            return await GetJsonAsync(patientUrl);
        }

        // Method to get the patient's medications by patient ID.
        public async Task<string> GetPatientMedicationsAsync(string patientId)
        {
            string medicationUrl = $"https://api.preview.platform.athenahealth.com/v1/{_accountNumber}/chart/{patientId}/medications?departmentid=1";
            return await GetJsonAsync(medicationUrl);
        }

        // Method to get the patient's lab results by patient ID.
        public async Task<string> GetPatientLabResultsAsync(string patientId)
        {
            string labResultsUrl = $"https://api.preview.platform.athenahealth.com/v1/{_accountNumber}/chart/{patientId}/labresults?departmentid=1";
            return await GetJsonAsync(labResultsUrl);
        }

        // Method to get the patient's custom fields by patient ID.
        public async Task<string> GetPatientCustomFieldsResultsAsync(string patientId)
        {
            string customFieldsUrl = $"https://api.preview.platform.athenahealth.com/v1/{_accountNumber}/patients/{patientId}/customfields?departmentid=1";
            return await GetJsonAsync(customFieldsUrl);
        }

        public async Task<string> GetPatientsBookedAppointmentsResultsAsync(string patientId)
        {
            string customFieldsUrl = $"https://api.preview.platform.athenahealth.com/v1/{_accountNumber}/appointments/booked?startDate=01/01/2024&enddate=04/01/2025&patientid={patientId}&departmentid=1";
            return await GetJsonAsync(customFieldsUrl);
        }

        /// <summary>
        /// Method to update the note for a given appointment.
        /// </summary>
        /// <param name="appointmentId">The appointment id.</param>
        /// <param name="noteId">The note id.</param>
        /// <param name="noteText">The new note text.</param>
        /// <param name="displayOnSchedule">Whether the note should display on schedule.</param>
        /// <returns>Raw JSON response from the API.</returns>
        public async Task<string> UpdateAppointmentNoteAsync(int appointmentId, int noteId, string noteText, bool displayOnSchedule)
        {
            // Construct the URL for updating the note.
            // _accountNumber is the "practiceid" in your scenario.
            string url = $"https://api.preview.platform.athenahealth.com/v1/{_accountNumber}/appointments/{appointmentId}/notes/{noteId}";

            // The request body must match what Athena expects: "notetext" and "displayonschedule".
            var requestBody = new
            {
                notetext = noteText,
                displayonschedule = displayOnSchedule
            };

            // Make the PUT call and return the response.
            return await PutJsonAsync(url, noteText, displayOnSchedule.ToString());
        }

    }
}
