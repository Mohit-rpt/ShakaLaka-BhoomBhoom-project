using System;
using System.Collections;
using System.Diagnostics;
using UnityEngine.Networking;

namespace ShakaLaka.AI
{
    /// <summary>
    /// The only class that touches Unity networking. One call is one HTTP attempt; retries are
    /// the service's job so the policy lives in one testable place.
    /// </summary>
    public sealed class HttpRecognitionClient : IRecognitionClient
    {
        private readonly RecognitionOptions _options;

        public HttpRecognitionClient(RecognitionOptions options)
        {
            _options = (options ?? new RecognitionOptions()).Normalised();
        }

        public IEnumerator Send(byte[] png, string locale, Action<RecognitionResponse> onCompleted)
        {
            if (onCompleted == null)
            {
                yield break;
            }

            Uri url;
            string urlError;
            if (!RecognitionRequest.TryBuildUrl(_options.BaseUrl, out url, out urlError))
            {
                onCompleted(RecognitionResponse.FromTransport(RecognitionFailure.Network, 0, urlError));
                yield break;
            }

            if (png == null || png.Length == 0)
            {
                onCompleted(RecognitionResponse.FromTransport(
                    RecognitionFailure.InvalidDrawing,
                    0,
                    "There are no drawing bytes to send."));
                yield break;
            }

            string boundary = RecognitionRequest.NewBoundary();
            byte[] body = RecognitionRequest.BuildMultipartBody(png, locale, boundary);
            var stopwatch = Stopwatch.StartNew();

            using (UnityWebRequest request = new UnityWebRequest(url.ToString(), UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = _options.TimeoutSeconds;
                request.SetRequestHeader("Content-Type", RecognitionRequest.ContentTypeFor(boundary));
                request.SetRequestHeader("Accept", "application/json");

                yield return request.SendWebRequest();

                long elapsed = stopwatch.ElapsedMilliseconds;
                string text = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;

                if (request.result == UnityWebRequest.Result.ProtocolError)
                {
                    onCompleted(RecognitionResponse.FromHttp((int)request.responseCode, text, elapsed));
                    yield break;
                }

                if (request.result == UnityWebRequest.Result.Success && request.responseCode > 0)
                {
                    onCompleted(RecognitionResponse.FromHttp((int)request.responseCode, text, elapsed));
                    yield break;
                }

                RecognitionFailure failure = request.result == UnityWebRequest.Result.DataProcessingError
                    ? RecognitionFailure.Malformed
                    : ClassifyConnectionFailure(request.error, elapsed);

                onCompleted(RecognitionResponse.FromTransport(failure, elapsed, request.error));
            }
        }

        /// <summary>
        /// UnityWebRequest reports a timeout as a connection error. Distinguishing them matters
        /// because only a real connection error is retried; a spent 20-second timeout is not.
        /// </summary>
        private RecognitionFailure ClassifyConnectionFailure(string error, long elapsedMilliseconds)
        {
            if (!string.IsNullOrEmpty(error))
            {
                string lowered = error.ToLowerInvariant();
                if (lowered.Contains("timed out") || lowered.Contains("timeout"))
                {
                    return RecognitionFailure.Timeout;
                }
            }

            long timeoutMilliseconds = _options.TimeoutSeconds * 1000L;
            if (elapsedMilliseconds >= timeoutMilliseconds - 500L)
            {
                return RecognitionFailure.Timeout;
            }

            return RecognitionFailure.Network;
        }
    }
}
