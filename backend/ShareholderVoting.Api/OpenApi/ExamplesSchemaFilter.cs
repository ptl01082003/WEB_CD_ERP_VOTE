using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using ShareholderVoting.Api.Contracts;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ShareholderVoting.Api.OpenApi;

public sealed class ExamplesSchemaFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (context.Type == typeof(AdminLoginRequest))
        {
            schema.Example = OpenApiAnyFactory.CreateFromJson("""
                {"username":"admin","password":"Admin@123456"}
                """);
        }
        else if (context.Type == typeof(CreateMeetingRequest))
        {
            schema.Example = OpenApiAnyFactory.CreateFromJson("""
                {"code":"DHCD-2026","name":"Dai hoi co dong thuong nien 2026","description":"Meeting do HĐQT trieu tap","scheduledAtUtc":"2026-05-20T02:00:00Z","timezone":"Asia/Bangkok"}
                """);
        }
        else if (context.Type == typeof(ImportShareholdersRequest))
        {
            schema.Example = OpenApiAnyFactory.CreateFromJson("""
                {"sourceFileName":"vsd-freeze-2026.json","rows":[{"shareholderCode":"SH001","shareholderName":"Nguyen Van A","email":"a@example.com","phone":"0901111111","shareQuantity":100000,"votingWeight":100000,"attendanceEligible":true,"votingEligible":true}]}
                """);
        }
        else if (context.Type == typeof(CheckinRequest))
        {
            schema.Example = OpenApiAnyFactory.CreateFromJson("""
                {"token":"eyJ...","scannerDeviceId":"SCANNER-01","idempotencyKey":"8d0f70c1-8d0a-45a9-b43c-676575c1a63c"}
                """);
        }
        else if (context.Type == typeof(CastVoteRequest))
        {
            schema.Example = OpenApiAnyFactory.CreateFromJson("""
                {"token":"eyJ...","resolutionId":10,"optionIds":[101],"idempotencyKey":"5fb3f15f-9973-4d26-a83f-744c5119af02"}
                """);
        }
        else if (context.Type == typeof(CreateProxyAuthorizationRequest))
        {
            schema.Example = OpenApiAnyFactory.CreateFromJson("""
                {"grantorSnapshotId":25,"delegateName":"Tran Thi B","delegateNationalIdMasked":"***4567","delegateEmail":"proxy@example.com","delegatePhoneMasked":"***6789","scope":"AttendanceAndVote","effectiveFromUtc":"2026-05-20T00:00:00Z","effectiveToUtc":"2026-05-20T12:00:00Z","notes":"Uy quyen hop le cho ky hop nay"}
                """);
        }
    }
}
