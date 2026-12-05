using System;

namespace ShakaLaka.AI
{
    // Wire shapes from docs/API_CONTRACT.md. JsonUtility needs public fields, not properties.

    [Serializable]
    public sealed class RecognitionAlternativeDto
    {
        public string characterId;
        public float confidence;
    }

    [Serializable]
    public sealed class RecognitionSuccessDto
    {
        public string requestId;
        public string characterId;
        public float confidence;
        public string label;
        public RecognitionAlternativeDto[] alternatives;
        public string source;
        public bool fallback;
    }

    [Serializable]
    public sealed class RecognitionErrorDto
    {
        public string code;
        public string message;
        public string requestId;
    }

    /// <summary>Why a recognition attempt did not produce a usable match.</summary>
    public enum RecognitionFailure
    {
        None = 0,
        /// <summary>The backend could not be reached at all.</summary>
        Network = 1,
        /// <summary>No answer arrived within the timeout.</summary>
        Timeout = 2,
        /// <summary>The backend answered 5xx, or a status this client does not understand.</summary>
        ServerError = 3,
        RateLimited = 4,
        InvalidDrawing = 5,
        Unrecognized = 6,
        /// <summary>A 200 whose body was not the expected JSON.</summary>
        Malformed = 7,
        /// <summary>The backend named nothing that exists in this app's catalog.</summary>
        CatalogMismatch = 8
    }

    /// <summary>
    /// One attempt's result: either an HTTP response or a transport failure.
    /// Kept free of Unity networking types so it can be tested without a device.
    /// </summary>
    public sealed class RecognitionResponse
    {
        public readonly bool HasHttpResponse;
        public readonly int StatusCode;
        public readonly string Body;
        public readonly RecognitionFailure TransportFailure;
        public readonly long ElapsedMilliseconds;
        public readonly string Detail;

        private RecognitionResponse(
            bool hasHttpResponse,
            int statusCode,
            string body,
            RecognitionFailure transportFailure,
            long elapsedMilliseconds,
            string detail)
        {
            HasHttpResponse = hasHttpResponse;
            StatusCode = statusCode;
            Body = body;
            TransportFailure = transportFailure;
            ElapsedMilliseconds = elapsedMilliseconds;
            Detail = detail;
        }

        public static RecognitionResponse FromHttp(int statusCode, string body, long elapsedMilliseconds)
        {
            return new RecognitionResponse(
                true,
                statusCode,
                body ?? string.Empty,
                RecognitionFailure.None,
                elapsedMilliseconds,
                "HTTP " + statusCode);
        }

        public static RecognitionResponse FromTransport(
            RecognitionFailure failure,
            long elapsedMilliseconds,
            string detail)
        {
            return new RecognitionResponse(
                false,
                0,
                string.Empty,
                failure,
                elapsedMilliseconds,
                string.IsNullOrEmpty(detail) ? failure.ToString() : detail);
        }

        public bool IsSuccess
        {
            get { return HasHttpResponse && StatusCode == 200; }
        }
    }
}
