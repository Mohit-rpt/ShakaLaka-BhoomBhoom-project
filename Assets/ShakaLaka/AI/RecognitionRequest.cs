using System;
using System.IO;
using System.Text;

namespace ShakaLaka.AI
{
    /// <summary>
    /// Builds the URL and multipart body for POST /api/v1/recognize.
    /// Pure byte and string work, so it can be verified without a network or a device.
    /// </summary>
    public static class RecognitionRequest
    {
        public const string RecognizePath = "/api/v1/recognize";
        public const string ImageFieldName = "image";
        public const string LocaleFieldName = "locale";
        public const string ImageFileName = "drawing.png";
        public const string ImageContentType = "image/png";

        /// <summary>
        /// Joins a configured base URL and the recognition path. Rejects anything that is not
        /// plain http/https so a typo fails visibly in the log instead of as a silent timeout.
        /// </summary>
        public static bool TryBuildUrl(string baseUrl, out Uri url, out string error)
        {
            url = null;
            error = null;

            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                error = "The backend URL is empty.";
                return false;
            }

            string trimmed = baseUrl.Trim().TrimEnd('/');
            Uri parsed;
            if (!Uri.TryCreate(trimmed + RecognizePath, UriKind.Absolute, out parsed))
            {
                error = "The backend URL '" + baseUrl + "' is not a valid absolute URL.";
                return false;
            }

            if (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps)
            {
                error = "The backend URL must start with http:// or https://.";
                return false;
            }

            url = parsed;
            return true;
        }

        public static string NewBoundary()
        {
            return "----ShakaLaka" + Guid.NewGuid().ToString("N");
        }

        /// <summary>
        /// multipart/form-data with only the two fields in the contract. The locale part is
        /// omitted when blank so the backend keeps its own default.
        /// </summary>
        public static byte[] BuildMultipartBody(byte[] png, string locale, string boundary)
        {
            if (png == null || png.Length == 0)
            {
                throw new ArgumentException("png must contain the drawing's bytes", nameof(png));
            }

            if (string.IsNullOrEmpty(boundary))
            {
                throw new ArgumentException("boundary must not be empty", nameof(boundary));
            }

            using (var stream = new MemoryStream(png.Length + 512))
            {
                WriteText(stream, "--" + boundary + "\r\n");
                WriteText(
                    stream,
                    "Content-Disposition: form-data; name=\"" + ImageFieldName + "\"; filename=\"" +
                    ImageFileName + "\"\r\n");
                WriteText(stream, "Content-Type: " + ImageContentType + "\r\n\r\n");
                stream.Write(png, 0, png.Length);
                WriteText(stream, "\r\n");

                if (!string.IsNullOrWhiteSpace(locale))
                {
                    WriteText(stream, "--" + boundary + "\r\n");
                    WriteText(stream, "Content-Disposition: form-data; name=\"" + LocaleFieldName + "\"\r\n\r\n");
                    WriteText(stream, locale.Trim() + "\r\n");
                }

                WriteText(stream, "--" + boundary + "--\r\n");
                return stream.ToArray();
            }
        }

        public static string ContentTypeFor(string boundary)
        {
            return "multipart/form-data; boundary=" + boundary;
        }

        private static void WriteText(Stream stream, string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            stream.Write(bytes, 0, bytes.Length);
        }
    }
}
