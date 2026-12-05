using UnityEngine;

namespace ShakaLaka.AI
{
    /// <summary>
    /// Parses the two documented body shapes. Never throws: a malformed body is a
    /// normal outcome the resolver turns into a friendly fallback.
    /// </summary>
    public static class RecognitionResponseParser
    {
        public static bool TryParseSuccess(string body, out RecognitionSuccessDto dto)
        {
            dto = null;
            if (string.IsNullOrWhiteSpace(body))
            {
                return false;
            }

            RecognitionSuccessDto parsed;
            try
            {
                parsed = JsonUtility.FromJson<RecognitionSuccessDto>(body);
            }
            catch (System.Exception)
            {
                return false;
            }

            if (parsed == null || string.IsNullOrEmpty(parsed.characterId))
            {
                return false;
            }

            dto = parsed;
            return true;
        }

        public static bool TryParseError(string body, out RecognitionErrorDto dto)
        {
            dto = null;
            if (string.IsNullOrWhiteSpace(body))
            {
                return false;
            }

            RecognitionErrorDto parsed;
            try
            {
                parsed = JsonUtility.FromJson<RecognitionErrorDto>(body);
            }
            catch (System.Exception)
            {
                return false;
            }

            if (parsed == null || string.IsNullOrEmpty(parsed.code))
            {
                return false;
            }

            dto = parsed;
            return true;
        }
    }
}
