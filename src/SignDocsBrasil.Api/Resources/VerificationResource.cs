using SignDocsBrasil.Api.Internal;
using SignDocsBrasil.Api.Models;

namespace SignDocsBrasil.Api.Resources;

public sealed class VerificationResource
{
    private readonly SignDocsHttpClient _client;

    internal VerificationResource(SignDocsHttpClient client) => _client = client;

    public async Task<VerificationResponse?> VerifyAsync(
        string evidenceId,
        TimeSpan? timeout = null,
        CancellationToken ct = default)
    {
        return await _client.RequestNoAuthAsync<VerificationResponse>(
            HttpMethod.Get,
            $"/v1/verify/{evidenceId}",
            timeout: timeout,
            ct: ct).ConfigureAwait(false);
    }

    public async Task<VerificationDownloadsResponse?> DownloadsAsync(
        string evidenceId,
        TimeSpan? timeout = null,
        CancellationToken ct = default)
    {
        return await _client.RequestNoAuthAsync<VerificationDownloadsResponse>(
            HttpMethod.Get,
            $"/v1/verify/{evidenceId}/downloads",
            timeout: timeout,
            ct: ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies a multi-signer envelope by its ID. Returns envelope status,
    /// the list of signers (each with an <c>EvidenceId</c> for drill-down via
    /// <see cref="VerifyAsync"/>), and consolidated download URLs. For
    /// non-PDF envelopes signed with digital certificates, the consolidated
    /// <c>.p7s</c> containing every signer's <c>SignerInfo</c> is exposed via
    /// <see cref="EnvelopeVerificationDownloads.ConsolidatedSignature"/>.
    /// This endpoint does not require authentication.
    /// </summary>
    public async Task<EnvelopeVerificationResponse?> VerifyEnvelopeAsync(
        string envelopeId,
        TimeSpan? timeout = null,
        CancellationToken ct = default)
    {
        return await _client.RequestNoAuthAsync<EnvelopeVerificationResponse>(
            HttpMethod.Get,
            $"/v1/verify/envelope/{envelopeId}",
            timeout: timeout,
            ct: ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Inspects an arbitrary PDF for embedded signatures (PAdES, PKCS#7, legacy,
    /// or ICP-Brasil digital certificate) and reports what was detected. Unlike
    /// the other verification methods, this endpoint is <strong>authenticated</strong>:
    /// a Bearer token is sent and the <c>verification:write</c> scope is required.
    /// It is available with <strong>production credentials only</strong>.
    /// <para>
    /// Set <see cref="VerifyDocumentRequest.Validate"/> to <c>true</c> to also validate each
    /// signature against ICP-Brasil (results in <see cref="DetectedSignature.Validation"/> and
    /// <see cref="VerifyDocumentResponse.Validation"/>). Validation is contracted separately:
    /// tenants without it get 403, and it consumes the <c>signatureValidations</c> quota instead
    /// of <c>verification</c>. A certificate that expired <em>after</em> signing still yields
    /// <c>VALID</c>; only proven revocation, tampering, or a non-ICP chain yield <c>INVALID</c>;
    /// an unreachable CRL yields <c>INDETERMINATE</c>. The response never contains signer identity.
    /// </para>
    /// </summary>
    /// <param name="request">
    /// The document to inspect; <see cref="VerifyDocumentRequest.Content"/> must be
    /// the base64-encoded PDF.
    /// </param>
    /// <param name="idempotencyKey">
    /// Optional idempotency key; one is generated when omitted. The endpoint is
    /// metered and its answer is a pure function of the PDF, so an unkeyed retry
    /// pays the verification quota twice for an identical result.
    /// </param>
    /// <param name="timeout">Optional per-request timeout override.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<VerifyDocumentResponse?> VerifyDocumentAsync(
        VerifyDocumentRequest request,
        string? idempotencyKey = null,
        TimeSpan? timeout = null,
        CancellationToken ct = default)
    {
        // Metered, and the answer is a pure function of the PDF — an unkeyed
        // retry pays the verification quota twice for an identical result.
        return await _client.RequestWithIdempotencyAsync<VerifyDocumentResponse>(
            HttpMethod.Post,
            "/v1/verify/document",
            body: request,
            idempotencyKey: idempotencyKey,
            timeout: timeout,
            ct: ct).ConfigureAwait(false);
    }
}
