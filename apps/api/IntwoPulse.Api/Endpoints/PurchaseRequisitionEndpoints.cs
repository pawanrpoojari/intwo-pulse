using FluentValidation;
using IntwoPulse.Api.Extensions;
using IntwoPulse.Application.Abstractions;
using IntwoPulse.Application.Dtos;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace IntwoPulse.Api.Endpoints;

public static class PurchaseRequisitionEndpoints
{
    public static RouteGroupBuilder MapPurchaseRequisitionEndpoints(this RouteGroupBuilder api)
    {
        var pr = api.MapGroup("/purchase-requisitions").RequireAuthorization();

        pr.MapGet("/", ListAsync)
            .RequireFeature("purchase-requisitions")
            .WithName("ListPurchaseRequisitions");

        pr.MapGet("/{id}", GetAsync)
            .RequireFeature("purchase-requisitions")
            .WithName("GetPurchaseRequisition");

        pr.MapPost("/", CreateAsync)
            .RequireFeature("purchase-requisitions")
            .WithName("CreatePurchaseRequisition");

        pr.MapPut("/{id}", UpdateAsync)
            .RequireFeature("purchase-requisitions")
            .WithName("UpdatePurchaseRequisition");

        pr.MapGet("/{id}/lines", ListLinesAsync)
            .RequireFeature("purchase-requisitions")
            .WithName("ListPurchaseRequisitionLines");

        pr.MapPost("/{id}/lines", AddLineAsync)
            .RequireFeature("purchase-requisitions")
            .WithName("AddPurchaseRequisitionLine");

        pr.MapPut("/{id}/lines/{lineId}", UpdateLineAsync)
            .RequireFeature("purchase-requisitions")
            .WithName("UpdatePurchaseRequisitionLine");

        pr.MapDelete("/{id}/lines/{lineId}", DeleteLineAsync)
            .RequireFeature("purchase-requisitions")
            .WithName("DeletePurchaseRequisitionLine");

        pr.MapPost("/{id}/submit", SubmitAsync)
            .RequireFeature("purchase-requisitions")
            .WithName("SubmitPurchaseRequisition");

        pr.MapPost("/{id}/action", TakeActionAsync)
            .RequireFeature("purchase-requisitions")
            .WithName("TakePurchaseRequisitionAction");

        return api;
    }

    private static async Task<IResult> ListAsync(
        ID365Client d365,
        [FromQuery] string? status,
        [FromQuery] string? search,
        [FromQuery] string? legalEntity,
        CancellationToken cancellationToken)
    {
        var items = await d365.ListPurchaseRequisitionsAsync(status, search, legalEntity, cancellationToken);
        return Results.Ok(items);
    }

    private static async Task<IResult> GetAsync(
        ID365Client d365,
        string id,
        CancellationToken cancellationToken)
    {
        var item = await d365.GetPurchaseRequisitionAsync(id, cancellationToken);
        return item is null ? Results.NotFound() : Results.Ok(item);
    }

    private static async Task<IResult> CreateAsync(
        ID365Client d365,
        IValidator<CreatePurchaseRequisitionRequest> validator,
        [FromBody] CreatePurchaseRequisitionRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (validation.ToValidationProblem() is { } problem)
        {
            return problem;
        }

        var created = await d365.CreatePurchaseRequisitionAsync(request, cancellationToken);
        return Results.Created($"/api/v1/purchase-requisitions/{created.Id}", created);
    }

    private static async Task<IResult> UpdateAsync(
        ID365Client d365,
        IValidator<UpdatePurchaseRequisitionRequest> validator,
        string id,
        [FromBody] UpdatePurchaseRequisitionRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (validation.ToValidationProblem() is { } problem)
        {
            return problem;
        }

        try
        {
            var updated = await d365.UpdatePurchaseRequisitionAsync(id, request, cancellationToken);
            return Results.Ok(updated);
        }
        catch (KeyNotFoundException)
        {
            return Results.NotFound();
        }
    }

    private static async Task<IResult> ListLinesAsync(
        ID365Client d365,
        string id,
        CancellationToken cancellationToken)
    {
        try
        {
            var lines = await d365.ListLinesAsync(id, cancellationToken);
            return Results.Ok(lines);
        }
        catch (KeyNotFoundException)
        {
            return Results.NotFound();
        }
    }

    private static async Task<IResult> AddLineAsync(
        ID365Client d365,
        IValidator<CreatePurchaseRequisitionLineRequest> validator,
        string id,
        [FromBody] CreatePurchaseRequisitionLineRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (validation.ToValidationProblem() is { } problem)
        {
            return problem;
        }

        try
        {
            var line = await d365.AddLineAsync(id, request, cancellationToken);
            return Results.Created($"/api/v1/purchase-requisitions/{id}/lines/{line.Id}", line);
        }
        catch (KeyNotFoundException)
        {
            return Results.NotFound();
        }
    }

    private static async Task<IResult> UpdateLineAsync(
        ID365Client d365,
        IValidator<UpdatePurchaseRequisitionLineRequest> validator,
        string id,
        string lineId,
        [FromBody] UpdatePurchaseRequisitionLineRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (validation.ToValidationProblem() is { } problem)
        {
            return problem;
        }

        try
        {
            var line = await d365.UpdateLineAsync(id, lineId, request, cancellationToken);
            return Results.Ok(line);
        }
        catch (KeyNotFoundException)
        {
            return Results.NotFound();
        }
    }

    private static async Task<IResult> DeleteLineAsync(
        ID365Client d365,
        string id,
        string lineId,
        CancellationToken cancellationToken)
    {
        try
        {
            await d365.DeleteLineAsync(id, lineId, cancellationToken);
            return Results.NoContent();
        }
        catch (KeyNotFoundException)
        {
            return Results.NotFound();
        }
    }

    private static async Task<IResult> SubmitAsync(
        ID365Client d365,
        string id,
        [FromBody] SubmitWorkflowRequest? request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await d365.SubmitToWorkflowAsync(id, request?.Comment, cancellationToken);
            return Results.Ok(result);
        }
        catch (KeyNotFoundException)
        {
            return Results.NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status409Conflict, title: "Cannot submit");
        }
    }

    private static async Task<IResult> TakeActionAsync(
        ID365Client d365,
        IValidator<WorkflowActionRequest> validator,
        string id,
        [FromBody] WorkflowActionRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (validation.ToValidationProblem() is { } problem)
        {
            return problem;
        }

        try
        {
            var result = await d365.TakeWorkflowActionAsync(id, request.Action, request.Comment, cancellationToken);
            return Results.Ok(result);
        }
        catch (KeyNotFoundException)
        {
            return Results.NotFound();
        }
    }

    private sealed record SubmitWorkflowRequest(string? Comment);
}
