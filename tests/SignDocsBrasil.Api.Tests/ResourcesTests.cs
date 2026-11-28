using System.Text.Json;
using SignDocsBrasil.Api.Internal;
using SignDocsBrasil.Api.Models;
using SignDocsBrasil.Api.Resources;
using SignDocsBrasil.Api.Tests.Helpers;

namespace SignDocsBrasil.Api.Tests;

public class ResourcesTests : IDisposable
{
    private readonly SignDocsHttpClient _client;
    private readonly MockHttpHandler _handler;

    public ResourcesTests()
    {
        (_client, _handler) = TestClientFactory.Create();
    }

    public void Dispose() => _client.Dispose();

    // --- Health ---

    [Fact]
    public async Task Health_Check_ReturnsHealthCheckResponse()
    {
        string body = FixtureLoader.LoadResponseBody("health-check.json");
        _handler.EnqueueJson(200, body);

        var resource = new HealthResource(_client);
        HealthCheckResponse? result = await resource.CheckAsync();

        Assert.NotNull(result);
        Assert.Equal("healthy", result!.Status);
        Assert.Equal("1.0.0", result.Version);
    }

    [Fact]
    public async Task Health_Check_NoAuthHeaderSent()
    {
        string body = FixtureLoader.LoadResponseBody("health-check.json");
        _handler.EnqueueJson(200, body);

        var resource = new HealthResource(_client);
        await resource.CheckAsync();

        // Only 1 request (no token request)
        Assert.Single(_handler.Requests);
        Assert.False(_handler.Requests[0].Headers.Contains("Authorization"));
    }

    [Fact]
    public async Task Health_Check_HasServicesInfo()
    {
        string body = FixtureLoader.LoadResponseBody("health-check.json");
        _handler.EnqueueJson(200, body);

        var resource = new HealthResource(_client);
        HealthCheckResponse? result = await resource.CheckAsync();

        Assert.NotNull(result!.Services);
        Assert.Contains("dynamodb", result.Services!.Keys);
        Assert.Contains("s3", result.Services!.Keys);
        Assert.Contains("cognito", result.Services!.Keys);
    }

    [Fact]
    public async Task Health_History_ReturnsHistoryResponse()
    {
        _handler.EnqueueJson(200, """{"entries":[]}""");

        var resource = new HealthResource(_client);
        HealthHistoryResponse? result = await resource.HistoryAsync();

        Assert.NotNull(result);
        Assert.Empty(result!.Entries!);
    }

    // --- Webhooks ---

    [Fact]
    public async Task Webhooks_Register_ReturnsResponse()
    {
        _handler.EnqueueToken();
        string body = FixtureLoader.LoadResponseBody("webhooks-register.json");
        _handler.EnqueueJson(201, body);

        var resource = new WebhooksResource(_client);
        var request = new RegisterWebhookRequest
        {
            Url = "https://example.com/webhooks/signdocs",
            Events = new List<string> { "TRANSACTION.COMPLETED" }
        };

        RegisterWebhookResponse? result = await resource.RegisterAsync(request);

        Assert.NotNull(result);
        Assert.Equal("wh-uuid-001", result!.WebhookId);
        Assert.Equal("ACTIVE", result.Status);
    }

    [Fact]
    public async Task Webhooks_Register_SetsIdempotencyKey()
    {
        _handler.EnqueueToken();
        string body = FixtureLoader.LoadResponseBody("webhooks-register.json");
        _handler.EnqueueJson(201, body);

        var resource = new WebhooksResource(_client);
        var request = new RegisterWebhookRequest
        {
            Url = "https://example.com/hook",
            Events = new List<string> { "TRANSACTION.COMPLETED" }
        };

        await resource.RegisterAsync(request, idempotencyKey: "idem-key-001");

        HttpRequestMessage apiRequest = _handler.Requests[1];
        Assert.Equal("idem-key-001",
            apiRequest.Headers.GetValues("X-Idempotency-Key").First());
    }

    [Fact]
    public async Task Webhooks_Register_HasSecret()
    {
        _handler.EnqueueToken();
        string body = FixtureLoader.LoadResponseBody("webhooks-register.json");
        _handler.EnqueueJson(201, body);

        var resource = new WebhooksResource(_client);
        var request = new RegisterWebhookRequest
        {
            Url = "https://example.com/hook",
            Events = new List<string> { "TRANSACTION.COMPLETED" }
        };

        RegisterWebhookResponse? result = await resource.RegisterAsync(request);

        Assert.NotNull(result!.Secret);
        Assert.StartsWith("whsec_", result.Secret!);
    }

    [Fact]
    public async Task Webhooks_Delete_CompletesWithoutError()
    {
        _handler.EnqueueToken();
        _handler.EnqueueNoContent();

        var resource = new WebhooksResource(_client);
        await resource.DeleteAsync("wh-uuid-001");

        HttpRequestMessage apiRequest = _handler.Requests[1];
        Assert.Equal(HttpMethod.Delete, apiRequest.Method);
        Assert.EndsWith("/v1/webhooks/wh-uuid-001", apiRequest.RequestUri!.ToString());
    }

    [Fact]
    public async Task Webhooks_List_ReturnsListOfWebhooks()
    {
        _handler.EnqueueToken();
        _handler.EnqueueJson(200, """{"webhooks":[{"webhookId":"wh-001","url":"https://ex.com","events":["TRANSACTION.COMPLETED"],"status":"ACTIVE","createdAt":"2024-01-01T00:00:00Z"}],"count":1}""");

        var resource = new WebhooksResource(_client);
        List<Webhook>? result = await resource.ListAsync();

        Assert.NotNull(result);
        Assert.Single(result!);
        Assert.Equal("wh-001", result[0].WebhookId);
    }

    [Fact]
    public async Task Webhooks_Test_ReturnsTestResponse()
    {
        _handler.EnqueueToken();
        _handler.EnqueueJson(200, """{"webhookId":"wh-uuid-001","testDelivery":{"httpStatus":200,"success":true,"timestamp":"2026-04-27T01:23:28.323Z"}}""");

        var resource = new WebhooksResource(_client);
        WebhookTestResponse? result = await resource.TestAsync("wh-uuid-001");

        Assert.NotNull(result);
        Assert.Equal("wh-uuid-001", result!.WebhookId);
        Assert.NotNull(result.TestDelivery);
        Assert.Equal(200, result.TestDelivery.HttpStatus);
        Assert.True(result.TestDelivery.Success);
        Assert.Equal("2026-04-27T01:23:28.323Z", result.TestDelivery.Timestamp);
        Assert.Null(result.TestDelivery.Error);
    }

    [Fact]
    public async Task Webhooks_Test_RoundTripsErrorField()
    {
        _handler.EnqueueToken();
        _handler.EnqueueJson(200, """{"webhookId":"wh-uuid-002","testDelivery":{"httpStatus":502,"success":false,"error":"Bad Gateway","timestamp":"2026-04-27T01:23:28.323Z"}}""");

        var resource = new WebhooksResource(_client);
        WebhookTestResponse? result = await resource.TestAsync("wh-uuid-002");

        Assert.NotNull(result);
        Assert.Equal("wh-uuid-002", result!.WebhookId);
        Assert.Equal(502, result.TestDelivery.HttpStatus);
        Assert.False(result.TestDelivery.Success);
        Assert.Equal("Bad Gateway", result.TestDelivery.Error);
    }

    // --- Users ---

    [Fact]
    public async Task Users_Enroll_UsesPutMethod()
    {
        _handler.EnqueueToken();
        string body = FixtureLoader.LoadResponseBody("users-enroll.json");
        _handler.EnqueueJson(200, body);

        var resource = new UsersResource(_client);
        var request = new EnrollUserRequest
        {
            Image = "/9j/4AAQSkZJRg...",
            Cpf = "12345678901",
            Source = "BASE64_IMAGE"
        };

        await resource.EnrollAsync("user-ext-001", request);

        HttpRequestMessage apiRequest = _handler.Requests[1];
        Assert.Equal(HttpMethod.Put, apiRequest.Method);
        Assert.EndsWith("/v1/users/user-ext-001/enrollment", apiRequest.RequestUri!.ToString());
    }

    [Fact]
    public async Task Users_Enroll_ReturnsResponse()
    {
        _handler.EnqueueToken();
        string body = FixtureLoader.LoadResponseBody("users-enroll.json");
        _handler.EnqueueJson(200, body);

        var resource = new UsersResource(_client);
        var request = new EnrollUserRequest();

        EnrollUserResponse? result = await resource.EnrollAsync("user-ext-001", request);

        Assert.NotNull(result);
        Assert.Equal("user-ext-001", result!.UserExternalId);
    }

    // --- Verification ---

    [Fact]
    public async Task Verification_Verify_ReturnsResponse()
    {
        string body = FixtureLoader.LoadResponseBody("verification-verify.json");
        _handler.EnqueueJson(200, body);

        var resource = new VerificationResource(_client);
        VerificationResponse? result = await resource.VerifyAsync("ev-uuid-001");

        Assert.NotNull(result);
        Assert.Equal("ev-uuid-001", result!.EvidenceId);
        Assert.Equal("COMPLETED", result.Status);
    }

    [Fact]
    public async Task Verification_Verify_NoAuthHeaderSent()
    {
        string body = FixtureLoader.LoadResponseBody("verification-verify.json");
        _handler.EnqueueJson(200, body);

        var resource = new VerificationResource(_client);
        await resource.VerifyAsync("ev-uuid-001");

        Assert.Single(_handler.Requests);
        Assert.False(_handler.Requests[0].Headers.Contains("Authorization"));
    }

    [Fact]
    public async Task Verification_Verify_HasSignerInfo()
    {
        string body = FixtureLoader.LoadResponseBody("verification-verify.json");
        _handler.EnqueueJson(200, body);

        var resource = new VerificationResource(_client);
        VerificationResponse? result = await resource.VerifyAsync("ev-uuid-001");

        Assert.NotNull(result!.Signer);
        Assert.Equal("Jo\u00e3o Silva", result.Signer!.DisplayName);
    }

    [Fact]
    public async Task Verification_Verify_HasSteps()
    {
        string body = FixtureLoader.LoadResponseBody("verification-verify.json");
        _handler.EnqueueJson(200, body);

        var resource = new VerificationResource(_client);
        VerificationResponse? result = await resource.VerifyAsync("ev-uuid-001");

        Assert.NotNull(result!.Steps);
        Assert.Single(result.Steps!);
        Assert.Equal("CLICK_ACCEPT", result.Steps![0].Type);
    }

    [Fact]
    public async Task Verification_VerifyDocument_ReturnsResponse()
    {
        _handler.EnqueueToken();
        string body = FixtureLoader.LoadResponseBody("verification-document.json");
        _handler.EnqueueJson(200, body);

        var resource = new VerificationResource(_client);
        var request = new VerifyDocumentRequest
        {
            Content = "JVBERi0xLjQK...",
            Filename = "contract.pdf"
        };

        VerifyDocumentResponse? result = await resource.VerifyDocumentAsync(request);

        Assert.NotNull(result);
        Assert.True(result!.Signed);
        Assert.Equal(1, result.SignatureCount);
        Assert.NotNull(result.Signatures);
        Assert.Single(result.Signatures!);
        Assert.Equal("pkcs7", result.Signatures![0].Type);
        Assert.Equal("adbe.pkcs7.detached", result.Signatures[0].SubFilter);
        Assert.Equal(1.0, result.Signatures[0].Confidence);
        Assert.Equal("2024-11-15T00:01:00.000Z", result.CheckedAt);
    }

    [Fact]
    public async Task Verification_VerifyDocument_UsesAuthenticatedPost()
    {
        _handler.EnqueueToken();
        string body = FixtureLoader.LoadResponseBody("verification-document.json");
        _handler.EnqueueJson(200, body);

        var resource = new VerificationResource(_client);
        await resource.VerifyDocumentAsync(new VerifyDocumentRequest { Content = "JVBERi0xLjQK..." });

        // First request is the token exchange, second is the API call (authenticated).
        Assert.Equal(2, _handler.Requests.Count);
        HttpRequestMessage apiRequest = _handler.Requests[1];
        Assert.Equal(HttpMethod.Post, apiRequest.Method);
        Assert.EndsWith("/v1/verify/document", apiRequest.RequestUri!.ToString());
        Assert.True(apiRequest.Headers.Contains("Authorization"));
    }

    [Fact]
    public async Task Verification_VerifyDocument_OmitsValidationParamsWhenUnset()
    {
        _handler.EnqueueToken();
        _handler.EnqueueJson(200,
            "{\"signed\":false,\"signatureCount\":0,\"signatures\":[],\"checkedAt\":\"2024-11-15T00:00:00.000Z\"}");

        await new VerificationResource(_client).VerifyDocumentAsync(
            new VerifyDocumentRequest { Content = "JVBERi0xLjQK" });

        string body = _handler.RequestBodies[1]!;
        Assert.DoesNotContain("validate", body);
        Assert.DoesNotContain("checkRevocation", body);
    }

    [Fact]
    public async Task Verification_VerifyDocument_SendsValidationParamsWhenSet()
    {
        _handler.EnqueueToken();
        _handler.EnqueueJson(200,
            "{\"signed\":false,\"signatureCount\":0,\"signatures\":[],\"checkedAt\":\"2024-11-15T00:00:00.000Z\"}");

        await new VerificationResource(_client).VerifyDocumentAsync(
            new VerifyDocumentRequest { Content = "JVBERi0xLjQK", Validate = true, CheckRevocation = false });

        using var doc = System.Text.Json.JsonDocument.Parse(_handler.RequestBodies[1]!);
        Assert.True(doc.RootElement.GetProperty("validate").GetBoolean());
        Assert.False(doc.RootElement.GetProperty("checkRevocation").GetBoolean());
    }

    [Fact]
    public async Task Verification_VerifyDocument_SendsOnlyValidateWhenCheckRevocationUnset()
    {
        _handler.EnqueueToken();
        _handler.EnqueueJson(200,
            "{\"signed\":false,\"signatureCount\":0,\"signatures\":[],\"checkedAt\":\"2024-11-15T00:00:00.000Z\"}");

        await new VerificationResource(_client).VerifyDocumentAsync(
            new VerifyDocumentRequest { Content = "JVBERi0xLjQK", Validate = true });

        using var doc = System.Text.Json.JsonDocument.Parse(_handler.RequestBodies[1]!);
        Assert.True(doc.RootElement.GetProperty("validate").GetBoolean());
        Assert.False(doc.RootElement.TryGetProperty("checkRevocation", out _));
    }

    [Fact]
    public async Task Verification_VerifyDocument_DeserializesValidation()
    {
        _handler.EnqueueToken();
        _handler.EnqueueJson(200,
            "{\"signed\":true,\"signatureCount\":1,\"signatures\":[{\"method\":\"pkcs7_signature\",\"type\":\"pkcs7\",\"subFilter\":\"adbe.pkcs7.detached\",\"confidence\":1,\"validation\":{\"status\":\"VALID\",\"reasons\":[],\"integrity\":\"VALID\",\"certificateChain\":\"ICP_BRASIL\",\"certificateValidAtSigningTime\":true,\"revocation\":\"GOOD\",\"signingTime\":\"2026-10-05T20:20:19.000Z\",\"coversWholeDocument\":false,\"hasTimestamp\":true}}],\"validation\":{\"status\":\"VALID\",\"reasons\":[],\"validSignatures\":1,\"invalidSignatures\":0,\"indeterminateSignatures\":0,\"modifiedAfterLastSignature\":false,\"revocationChecked\":true},\"checkedAt\":\"2026-11-27T22:10:00.000Z\"}");

        VerifyDocumentResponse? result = await new VerificationResource(_client).VerifyDocumentAsync(
            new VerifyDocumentRequest { Content = "JVBERi0xLjQK", Validate = true });

        SignatureValidation? sv = result!.Signatures![0].Validation;
        Assert.NotNull(sv);
        Assert.Equal("VALID", sv!.Status);
        Assert.Empty(sv.Reasons!);
        Assert.Equal("VALID", sv.Integrity);
        Assert.Equal("ICP_BRASIL", sv.CertificateChain);
        Assert.True(sv.CertificateValidAtSigningTime);
        Assert.Equal("GOOD", sv.Revocation);
        Assert.Null(sv.RevokedAt);
        Assert.Equal("2026-10-05T20:20:19.000Z", sv.SigningTime);
        Assert.False(sv.CoversWholeDocument);
        Assert.True(sv.HasTimestamp);

        DocumentValidation? dv = result.Validation;
        Assert.NotNull(dv);
        Assert.Equal("VALID", dv!.Status);
        Assert.Empty(dv.Reasons!);
        Assert.Equal(1, dv.ValidSignatures);
        Assert.Equal(0, dv.InvalidSignatures);
        Assert.Equal(0, dv.IndeterminateSignatures);
        Assert.False(dv.ModifiedAfterLastSignature);
        Assert.True(dv.RevocationChecked);
        Assert.Equal("2026-11-27T22:10:00.000Z", result.CheckedAt);
    }

    [Fact]
    public async Task Verification_VerifyDocument_DeserializesRevokedAndUnknownEnumValues()
    {
        _handler.EnqueueToken();
        _handler.EnqueueJson(200,
            "{\"signed\":true,\"signatureCount\":1,\"signatures\":[{\"method\":\"pkcs7_signature\",\"type\":\"pkcs7\",\"confidence\":1,\"validation\":{\"status\":\"SOMETHING_NEW\",\"reasons\":[\"CERTIFICATE_REVOKED\",\"FUTURE_REASON\"],\"integrity\":\"VALID\",\"certificateChain\":\"ICP_BRASIL\",\"certificateValidAtSigningTime\":null,\"revocation\":\"REVOKED\",\"revokedAt\":\"2026-01-02T03:04:05.000Z\",\"signingTime\":null,\"coversWholeDocument\":true,\"hasTimestamp\":false}}],\"validation\":{\"status\":\"INVALID\",\"reasons\":[],\"validSignatures\":0,\"invalidSignatures\":1,\"indeterminateSignatures\":0,\"modifiedAfterLastSignature\":false,\"revocationChecked\":true},\"checkedAt\":\"2026-11-27T22:10:00.000Z\"}");

        VerifyDocumentResponse? result = await new VerificationResource(_client).VerifyDocumentAsync(
            new VerifyDocumentRequest { Content = "JVBERi0xLjQK", Validate = true });

        SignatureValidation sv = result!.Signatures![0].Validation!;
        Assert.Equal("SOMETHING_NEW", sv.Status);
        Assert.Equal(new[] { "CERTIFICATE_REVOKED", "FUTURE_REASON" }, sv.Reasons);
        Assert.Null(sv.CertificateValidAtSigningTime);
        Assert.Null(sv.SigningTime);
        Assert.Equal("REVOKED", sv.Revocation);
        Assert.Equal("2026-01-02T03:04:05.000Z", sv.RevokedAt);
        Assert.Equal(1, result.Validation!.InvalidSignatures);
    }

    [Fact]
    public async Task Verification_VerifyDocument_OldResponseHasNoValidation()
    {
        _handler.EnqueueToken();
        _handler.EnqueueJson(200, FixtureLoader.LoadResponseBody("verification-document.json"));

        VerifyDocumentResponse? result = await new VerificationResource(_client).VerifyDocumentAsync(
            new VerifyDocumentRequest { Content = "JVBERi0xLjQK..." });

        Assert.True(result!.Signed);
        Assert.Null(result.Validation);
        Assert.Null(result.Signatures![0].Validation);
    }

    // --- Evidence ---

    [Fact]
    public async Task Evidence_Get_ReturnsEvidence()
    {
        _handler.EnqueueToken();
        string body = FixtureLoader.LoadResponseBody("evidence-get.json");
        _handler.EnqueueJson(200, body);

        var resource = new EvidenceResource(_client);
        Evidence? result = await resource.GetAsync("tx-uuid-001");

        Assert.NotNull(result);
        Assert.Equal("ev-uuid-001", result!.EvidenceId);
        Assert.Equal("COMPLETED", result.Status);
    }

    [Fact]
    public async Task Evidence_Get_HasDocument()
    {
        _handler.EnqueueToken();
        string body = FixtureLoader.LoadResponseBody("evidence-get.json");
        _handler.EnqueueJson(200, body);

        var resource = new EvidenceResource(_client);
        Evidence? result = await resource.GetAsync("tx-uuid-001");

        Assert.NotNull(result!.Document);
        Assert.Equal("contract.pdf", result.Document!.Filename);
    }

    // --- Idempotency on AddSession / VerifyDocument ---

    [Fact]
    public async Task Envelopes_AddSession_SetsIdempotencyKey()
    {
        // AddSession went unkeyed while the client retries 429/500/503, so a
        // 500 became a second signer, a second quota charge and a second
        // invitation — and this response carries the only copy of ClientSecret.
        _handler.EnqueueToken();
        _handler.EnqueueJson(201, "{\"sessionId\":\"ss_1\"}");

        await new EnvelopesResource(_client).AddSessionAsync(
            "env_1", new AddEnvelopeSessionRequest(), idempotencyKey: "idem-signer-1");

        HttpRequestMessage apiRequest = _handler.Requests[1];
        Assert.Equal("idem-signer-1",
            apiRequest.Headers.GetValues("X-Idempotency-Key").First());
    }

    [Fact]
    public async Task Envelopes_AddSession_GeneratesKeyWhenOmitted()
    {
        _handler.EnqueueToken();
        _handler.EnqueueJson(201, "{\"sessionId\":\"ss_1\"}");

        await new EnvelopesResource(_client).AddSessionAsync(
            "env_1", new AddEnvelopeSessionRequest());

        HttpRequestMessage apiRequest = _handler.Requests[1];
        Assert.True(apiRequest.Headers.Contains("X-Idempotency-Key"),
            "AddSession sent no X-Idempotency-Key; an unkeyed retry double-charges");
    }

    [Fact]
    public async Task Verification_VerifyDocument_SetsIdempotencyKey()
    {
        // Metered, and the answer is a pure function of the PDF — an unkeyed
        // retry paid the verification quota twice for an identical result.
        _handler.EnqueueToken();
        _handler.EnqueueJson(200,
            "{\"signed\":false,\"signatureCount\":0,\"signatures\":[],\"checkedAt\":\"2024-11-15T00:00:00.000Z\"}");

        await new VerificationResource(_client).VerifyDocumentAsync(
            new VerifyDocumentRequest { Content = "JVBERi0xLjQK" }, idempotencyKey: "idem-vd-1");

        HttpRequestMessage apiRequest = _handler.Requests[1];
        Assert.Equal("idem-vd-1",
            apiRequest.Headers.GetValues("X-Idempotency-Key").First());
    }
}
