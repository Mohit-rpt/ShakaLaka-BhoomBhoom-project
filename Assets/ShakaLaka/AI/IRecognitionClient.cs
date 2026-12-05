using System;
using System.Collections;

namespace ShakaLaka.AI
{
    /// <summary>
    /// Sends one recognition attempt and reports exactly one response. Kept as an
    /// interface so the service's retry and fallback flow can be tested with a fake.
    /// </summary>
    public interface IRecognitionClient
    {
        IEnumerator Send(byte[] png, string locale, Action<RecognitionResponse> onCompleted);
    }
}
