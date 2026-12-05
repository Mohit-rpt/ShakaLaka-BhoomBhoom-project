using System;
using System.Collections.Generic;
using UnityEngine;
using ShakaLaka.Characters;

namespace ShakaLaka.AI
{
    /// <summary>
    /// Turns a transport response into something the app can show. This is the single place
    /// where the contract's status codes, the catalog and the confidence threshold meet, so
    /// no screen has to reimplement failure handling.
    /// </summary>
    public sealed class RecognitionOutcomeResolver
    {
        private const int MaxAlternatives = 3;

        private readonly CharacterCatalog _catalog;
        private readonly RecognitionOptions _options;

        public RecognitionOutcomeResolver(CharacterCatalog catalog, RecognitionOptions options)
        {
            _catalog = catalog ?? CharacterCatalog.CreateEmpty("No catalog was supplied.");
            _options = (options ?? new RecognitionOptions()).Normalised();
        }

        public RecognitionOutcome Resolve(RecognitionResponse response, int attempts)
        {
            if (response == null)
            {
                return Unavailable(null, RecognitionFailure.Malformed, "The client returned no response.", attempts);
            }

            if (!response.HasHttpResponse)
            {
                return Unavailable(response, response.TransportFailure, response.Detail, attempts);
            }

            if (response.IsSuccess)
            {
                return FromSuccess(response, attempts);
            }

            switch (response.StatusCode)
            {
                case 400:
                case 415:
                    return Create(
                        response,
                        RecognitionStatus.InvalidDrawing,
                        RecognitionFailure.InvalidDrawing,
                        RecognitionMessages.InvalidDrawing,
                        null,
                        false,
                        attempts);

                case 422:
                    return Create(
                        response,
                        RecognitionStatus.Unrecognized,
                        RecognitionFailure.Unrecognized,
                        RecognitionMessages.Unrecognized,
                        _catalog.FirstOrDefault(),
                        _catalog.Count > 0,
                        attempts);

                case 429:
                    return Create(
                        response,
                        RecognitionStatus.RateLimited,
                        RecognitionFailure.RateLimited,
                        RecognitionMessages.RateLimited,
                        _catalog.FirstOrDefault(),
                        _catalog.Count > 0,
                        attempts);

                default:
                    return Unavailable(response, RecognitionFailure.ServerError, response.Detail, attempts);
            }
        }

        private RecognitionOutcome FromSuccess(RecognitionResponse response, int attempts)
        {
            RecognitionSuccessDto dto;
            if (!RecognitionResponseParser.TryParseSuccess(response.Body, out dto))
            {
                return Unavailable(response, RecognitionFailure.Malformed, "Unreadable success body.", attempts);
            }

            CharacterDefinition chosen;
            bool remapped = false;
            if (!_catalog.TryGet(dto.characterId, out chosen))
            {
                chosen = null;
                if (dto.alternatives != null)
                {
                    for (int i = 0; i < dto.alternatives.Length; i++)
                    {
                        RecognitionAlternativeDto alternative = dto.alternatives[i];
                        if (alternative == null)
                        {
                            continue;
                        }

                        CharacterDefinition candidate;
                        if (_catalog.TryGet(alternative.characterId, out candidate))
                        {
                            chosen = candidate;
                            remapped = true;
                            break;
                        }
                    }
                }

                if (chosen == null)
                {
                    // The backend and this app disagree about what exists. Never guess.
                    return Create(
                        response,
                        RecognitionStatus.Unavailable,
                        RecognitionFailure.CatalogMismatch,
                        RecognitionMessages.CatalogMismatch,
                        _catalog.FirstOrDefault(),
                        _catalog.Count > 0,
                        attempts);
                }
            }

            float confidence = Mathf.Clamp01(dto.confidence);
            bool lowConfidence = confidence < _options.MinimumConfidence;

            RecognitionOutcome outcome = Create(
                response,
                lowConfidence ? RecognitionStatus.LowConfidence : RecognitionStatus.Matched,
                RecognitionFailure.None,
                lowConfidence ? RecognitionMessages.LowConfidence : RecognitionMessages.Matched,
                chosen,
                dto.fallback || remapped,
                attempts);

            outcome.Confidence = confidence;
            outcome.Label = string.IsNullOrWhiteSpace(dto.label) ? chosen.DisplayNameOrId : dto.label.Trim();
            outcome.RequestId = dto.requestId;
            outcome.AlternativeCharacterIds = CollectAlternatives(dto, chosen);
            return outcome;
        }

        private string[] CollectAlternatives(RecognitionSuccessDto dto, CharacterDefinition chosen)
        {
            if (dto.alternatives == null || dto.alternatives.Length == 0)
            {
                return new string[0];
            }

            var ids = new List<string>(MaxAlternatives);
            for (int i = 0; i < dto.alternatives.Length && ids.Count < MaxAlternatives; i++)
            {
                RecognitionAlternativeDto alternative = dto.alternatives[i];
                if (alternative == null || string.IsNullOrEmpty(alternative.characterId))
                {
                    continue;
                }

                CharacterDefinition definition;
                if (!_catalog.TryGet(alternative.characterId, out definition))
                {
                    continue;
                }

                if (chosen != null && string.Equals(definition.Id, chosen.Id, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                ids.Add(definition.Id);
            }

            return ids.ToArray();
        }

        private RecognitionOutcome Unavailable(
            RecognitionResponse response,
            RecognitionFailure failure,
            string detail,
            int attempts)
        {
            CharacterDefinition fallback = _catalog.FirstOrDefault();
            return Create(
                response,
                RecognitionStatus.Unavailable,
                failure,
                fallback != null ? RecognitionMessages.Unavailable : RecognitionMessages.UnavailableNoCharacters,
                fallback,
                fallback != null,
                attempts,
                detail);
        }

        private static RecognitionOutcome Create(
            RecognitionResponse response,
            RecognitionStatus status,
            RecognitionFailure failure,
            string message,
            CharacterDefinition character,
            bool isFallback,
            int attempts,
            string detail = null)
        {
            return new RecognitionOutcome
            {
                Status = status,
                Character = character,
                Confidence = 0f,
                Label = character != null ? character.DisplayNameOrId : string.Empty,
                AlternativeCharacterIds = new string[0],
                Message = message,
                IsFallback = isFallback,
                Failure = failure,
                HttpStatus = response != null ? response.StatusCode : 0,
                RequestId = string.Empty,
                Attempts = attempts,
                TechnicalDetail = detail ?? (response != null ? response.Detail : string.Empty)
            };
        }
    }
}
