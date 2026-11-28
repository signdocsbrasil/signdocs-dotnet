using System.Text.Json.Serialization;

namespace SignDocsBrasil.Api.Models;

/// <summary>
/// Request body for <see cref="SignDocsBrasil.Api.Resources.VerificationResource.VerifyDocumentAsync"/>.
/// </summary>
public class VerifyDocumentRequest
{
    /// <summary>Base64-encoded PDF document content to inspect for signatures. Required.</summary>
    [JsonPropertyName("content")]
    public string? Content { get; set; }

    /// <summary>Optional original filename of the document.</summary>
    [JsonPropertyName("filename")]
    public string? Filename { get; set; }

    /// <summary>
    /// Optional. When <c>true</c>, each signature is validated (integrity, chain to an
    /// ICP-Brasil root, certificate validity at signing time, CRL revocation) and the response
    /// carries <see cref="VerifyDocumentResponse.Validation"/> and
    /// <see cref="DetectedSignature.Validation"/>. Contracted separately (403 otherwise); consumes
    /// the <c>signatureValidations</c> quota. Omitted from the request when <c>null</c>
    /// (server default: <c>false</c>).
    /// </summary>
    [JsonPropertyName("validate")]
    public bool? Validate { get; set; }

    /// <summary>
    /// Optional. Whether to check certificate revocation (CRL) during validation. Only allowed
    /// together with <see cref="Validate"/> = <c>true</c> (the server returns 400 otherwise).
    /// Omitted from the request when <c>null</c> (server default: <c>true</c>).
    /// </summary>
    [JsonPropertyName("checkRevocation")]
    public bool? CheckRevocation { get; set; }
}
