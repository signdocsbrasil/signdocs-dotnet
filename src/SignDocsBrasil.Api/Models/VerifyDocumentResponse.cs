using System.Text.Json.Serialization;

namespace SignDocsBrasil.Api.Models;

/// <summary>
/// Result of inspecting an arbitrary PDF for embedded signatures via
/// <see cref="SignDocsBrasil.Api.Resources.VerificationResource.VerifyDocumentAsync"/>.
/// </summary>
public record VerifyDocumentResponse(
    [property: JsonPropertyName("signed")] bool Signed,
    [property: JsonPropertyName("signatureCount")] int SignatureCount,
    [property: JsonPropertyName("signatures")] List<DetectedSignature>? Signatures,
    [property: JsonPropertyName("checkedAt")] string? CheckedAt,
    [property: JsonPropertyName("validation")] DocumentValidation? Validation = null
);

/// <summary>
/// A single signature detected inside the inspected PDF. <c>Type</c> is one of
/// <c>"pades"</c>, <c>"pkcs7"</c>, <c>"legacy"</c>, or <c>"digital_certificate"</c>.
/// </summary>
public record DetectedSignature(
    [property: JsonPropertyName("method")] string? Method,
    [property: JsonPropertyName("type")] string? Type,
    [property: JsonPropertyName("confidence")] double Confidence,
    [property: JsonPropertyName("subFilter")] string? SubFilter = null,
    [property: JsonPropertyName("filter")] string? Filter = null,
    [property: JsonPropertyName("validation")] SignatureValidation? Validation = null
);

/// <summary>
/// ICP-Brasil validation result for one signature. Present only when the request set
/// <c>Validate = true</c>. Enum-like fields are plain strings so unknown future values never
/// break deserialization.
/// </summary>
/// <param name="Status"><c>"VALID"</c>, <c>"INVALID"</c> or <c>"INDETERMINATE"</c>.</param>
/// <param name="Reasons">
/// Reason codes (open set), e.g. <c>"DIGEST_MISMATCH"</c>, <c>"NOT_ICP_BRASIL"</c>,
/// <c>"CERTIFICATE_REVOKED"</c>, <c>"REVOCATION_UNKNOWN"</c>.
/// </param>
/// <param name="Integrity"><c>"VALID"</c>, <c>"INVALID"</c> or <c>"UNKNOWN"</c>.</param>
/// <param name="CertificateChain">
/// <c>"ICP_BRASIL"</c>, <c>"NOT_ICP_BRASIL"</c>, <c>"INCOMPLETE"</c> or <c>"UNKNOWN"</c>.
/// </param>
/// <param name="CertificateValidAtSigningTime">Whether the certificate was valid at signing time; <c>null</c> when unknown.</param>
/// <param name="Revocation"><c>"GOOD"</c>, <c>"REVOKED"</c>, <c>"UNKNOWN"</c> or <c>"NOT_CHECKED"</c>.</param>
/// <param name="SigningTime">Signing time claimed by the signer (ISO 8601; not a timestamp); <c>null</c> when absent.</param>
/// <param name="CoversWholeDocument">Whether the signature covers the whole document.</param>
/// <param name="HasTimestamp">Whether an RFC 3161 timestamp token is present (not validated).</param>
/// <param name="RevokedAt">Revocation date-time (ISO 8601); only when <c>Revocation</c> is <c>"REVOKED"</c>.</param>
public record SignatureValidation(
    [property: JsonPropertyName("status")] string? Status,
    [property: JsonPropertyName("reasons")] List<string>? Reasons,
    [property: JsonPropertyName("integrity")] string? Integrity,
    [property: JsonPropertyName("certificateChain")] string? CertificateChain,
    [property: JsonPropertyName("certificateValidAtSigningTime")] bool? CertificateValidAtSigningTime,
    [property: JsonPropertyName("revocation")] string? Revocation,
    [property: JsonPropertyName("signingTime")] string? SigningTime,
    [property: JsonPropertyName("coversWholeDocument")] bool CoversWholeDocument,
    [property: JsonPropertyName("hasTimestamp")] bool HasTimestamp,
    [property: JsonPropertyName("revokedAt")] string? RevokedAt = null
);

/// <summary>
/// Document-level ICP-Brasil validation summary. Present only when the request set
/// <c>Validate = true</c>.
/// </summary>
/// <param name="Status"><c>"VALID"</c>, <c>"INVALID"</c> or <c>"INDETERMINATE"</c>.</param>
/// <param name="Reasons">Reason codes (open set), e.g. <c>"NO_SIGNATURES"</c>, <c>"MODIFIED_AFTER_LAST_SIGNATURE"</c>.</param>
/// <param name="ValidSignatures">Number of signatures with status <c>"VALID"</c>.</param>
/// <param name="InvalidSignatures">Number of signatures with status <c>"INVALID"</c>.</param>
/// <param name="IndeterminateSignatures">Number of signatures with status <c>"INDETERMINATE"</c>.</param>
/// <param name="ModifiedAfterLastSignature">Whether the document was modified after the last signature.</param>
/// <param name="RevocationChecked">Whether revocation was checked.</param>
public record DocumentValidation(
    [property: JsonPropertyName("status")] string? Status,
    [property: JsonPropertyName("reasons")] List<string>? Reasons,
    [property: JsonPropertyName("validSignatures")] int ValidSignatures,
    [property: JsonPropertyName("invalidSignatures")] int InvalidSignatures,
    [property: JsonPropertyName("indeterminateSignatures")] int IndeterminateSignatures,
    [property: JsonPropertyName("modifiedAfterLastSignature")] bool ModifiedAfterLastSignature,
    [property: JsonPropertyName("revocationChecked")] bool RevocationChecked
);
