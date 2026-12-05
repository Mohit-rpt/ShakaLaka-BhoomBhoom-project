using System;
using System.Collections;
using UnityEngine;
using ShakaLaka.Characters;

namespace ShakaLaka.AI
{
    /// <summary>
    /// Runs recognition for a screen: one attempt, at most one retry on a network error, then a
    /// friendly outcome. It never throws and never leaves the caller waiting without a callback,
    /// so the app keeps working with the backend switched off.
    /// </summary>
    public sealed class RecognitionService
    {
        private readonly IRecognitionClient _client;
        private readonly RecognitionOutcomeResolver _resolver;
        private readonly RecognitionOptions _options;

        public RecognitionService(IRecognitionClient client, CharacterCatalog catalog, RecognitionOptions options)
        {
            if (client == null)
            {
                throw new ArgumentNullException(nameof(client));
            }

            _options = (options ?? new RecognitionOptions()).Normalised();
            _client = client;
            _resolver = new RecognitionOutcomeResolver(catalog, _options);
        }

        public RecognitionOptions Options
        {
            get { return _options; }
        }

        public IEnumerator Recognize(byte[] png, Action<RecognitionOutcome> onCompleted)
        {
            if (onCompleted == null)
            {
                yield break;
            }

            RecognitionResponse response = null;
            int attempts = 0;

            while (attempts < 2)
            {
                attempts++;
                response = null;

                IEnumerator sendRoutine = null;
                Exception sendException = null;

                try
                {
                    sendRoutine = _client.Send(png, _options.Locale, delegate(RecognitionResponse result)
                    {
                        response = result;
                    });
                }
                catch (Exception exception)
                {
                    sendException = exception;
                }

                if (sendException == null && sendRoutine != null)
                {
                    try
                    {
                        while (true)
                        {
                            bool hasNext;
                            try
                            {
                                hasNext = sendRoutine.MoveNext();
                            }
                            catch (Exception exception)
                            {
                                sendException = exception;
                                break;
                            }

                            if (!hasNext)
                            {
                                break;
                            }

                            yield return sendRoutine.Current;
                        }
                    }
                    finally
                    {
                        IDisposable disposable = sendRoutine as IDisposable;
                        sendRoutine = null;
                        if (disposable != null)
                        {
                            disposable.Dispose();
                        }
                    }
                }

                if (sendException != null)
                {
                    // A transport that throws is a transport that failed, not a crashed app.
                    response = RecognitionResponse.FromTransport(
                        RecognitionFailure.Network,
                        0,
                        sendException.GetType().Name + ": " + sendException.Message);
                }

                if (response == null)
                {
                    response = RecognitionResponse.FromTransport(
                        RecognitionFailure.Malformed,
                        0,
                        "The recognition client did not report a result.");
                }

                bool canRetry = attempts < 2
                    && _options.RetryOnNetworkError
                    && RecognitionRetryPolicy.ShouldRetry(response);

                if (!canRetry)
                {
                    break;
                }

                Debug.Log("[Shaka Laka] Recognition had a network error; retrying once.");
            }

            RecognitionOutcome outcome = _resolver.Resolve(response, attempts);

            // Log ids and status only: never the drawing, the key or a stack trace.
            Debug.Log("[Shaka Laka] Recognition " + outcome + " detail=" + outcome.TechnicalDetail);

            onCompleted(outcome);
        }
    }
}
