using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using DatabaseTools.DbTools;
using DatabaseTools.DbTools.Models;
using LibDatabasesApi.CommandRequests;
using LibDatabasesApi.Handlers;
using LibDatabasesApi.Mappers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Serilog;
using SystemTools.ApiContracts.Errors;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.SharedKernel;
using SystemTools.SystemToolsShared;
using WebAgentContracts.WebAgentDatabasesApiContracts.V1.Requests;
using WebAgentContracts.WebAgentDatabasesApiContracts.V1.Responses;
using WebAgentContracts.WebAgentDatabasesApiContracts.V1.Routes;
using WebSystemTools.ApiKeyIdentity;

namespace LibDatabasesApi.Endpoints.V1;

// ReSharper disable once UnusedType.Global
public static class DatabasesEndpoints
{
    public static bool UseDatabasesEndpoints(this IEndpointRouteBuilder endpoints, ILogger? debugLogger)
    {
        debugLogger?.Information("{MethodName} Started", nameof(UseDatabasesEndpoints));

        RouteGroupBuilder group = endpoints
            .MapGroup(DatabaseApiRoutes.ApiBase + DatabaseApiRoutes.Database.DatabaseBase).RequireAuthorization();

        group.MapPost(DatabaseApiRoutes.Database.CheckRepairDatabase, CheckRepairDatabase);
        group.MapPost(DatabaseApiRoutes.Database.CreateBackup, CreateBackup);
        group.MapPost(DatabaseApiRoutes.Database.ExecuteCommand, ExecuteCommand);
        group.MapGet(DatabaseApiRoutes.Database.GetDatabaseNames, GetDatabaseNames);
        group.MapGet(DatabaseApiRoutes.Database.GetDatabaseFoldersSetNames, GetDatabaseFoldersSetNames);
        group.MapGet(DatabaseApiRoutes.Database.GetDatabaseConnectionNames, GetDatabaseConnectionNames);
        group.MapGet(DatabaseApiRoutes.Database.IsDatabaseExists, IsDatabaseExists);
        group.MapPut(DatabaseApiRoutes.Database.RestoreBackup, RestoreBackup);
        group.MapPost(DatabaseApiRoutes.Database.RecompileProcedures, RecompileProcedures);
        group.MapGet(DatabaseApiRoutes.Database.TestConnection, TestConnection);
        group.MapPost(DatabaseApiRoutes.Database.ChangeDatabaseRecoveryModel, ChangeDatabaseRecoveryModel);
        group.MapPost(DatabaseApiRoutes.Database.UpdateStatistics, UpdateStatistics);

        debugLogger?.Information("{MethodName} Finished", nameof(UseDatabasesEndpoints));

        return true;
    }

    // POST api/database/checkrepairdatabase/{databaseName}
    private static async Task<Results<Ok, BadRequest<Error[]>>> CheckRepairDatabase([FromRoute] string databaseName,
        ICurrentUserByApiKey currentUserByApiKey, ICommandHandler<CheckRepairDatabaseRequestCommand> handler,
        IMessagesDataManager messagesDataManager, CancellationToken cancellationToken = default)
    {
        string userName = currentUserByApiKey.Name;
        await messagesDataManager.SendMessage(userName, $"{nameof(CheckRepairDatabase)} started", cancellationToken);
        Debug.WriteLine($"Call {nameof(CheckRepairDatabaseCommandHandler)} from {nameof(CheckRepairDatabase)}");

        var command = CheckRepairDatabaseRequestCommand.Create(databaseName, userName);
        Result result = await handler.Handle(command, cancellationToken);

        await messagesDataManager.SendMessage(userName, $"{nameof(CheckRepairDatabase)} finished", cancellationToken);
        return result.Match<Results<Ok, BadRequest<Error[]>>>(() => TypedResults.Ok(),
            failure => TypedResults.BadRequest(failure.Error.ToErrorArray()));
    }

    // POST api/database/createbackup/{databaseName}/{dbServerFoldersSetName}
    private static async Task<Results<Ok<BackupFileParameters>, BadRequest<Error[]>>> CreateBackup(
        [FromRoute] string databaseName, [FromRoute] string dbServerFoldersSetName,
        [FromBody] CreateDatabaseBackupRequest dbBackupParameters, ICurrentUserByApiKey currentUserByApiKey,
        ICommandHandler<CreateBackupRequestCommand, BackupFileParameters> handler,
        IMessagesDataManager messagesDataManager, CancellationToken cancellationToken = default)
    {
        string userName = currentUserByApiKey.Name;
        await messagesDataManager.SendMessage(userName, $"{nameof(CreateBackup)} started", cancellationToken);
        Debug.WriteLine($"Call {nameof(CreateBackupCommandHandler)} from {nameof(CreateBackup)}");

        var command = new CreateBackupRequestCommand(databaseName, dbServerFoldersSetName, dbBackupParameters.AdaptTo(),
            userName);
        Result<BackupFileParameters> result = await handler.Handle(command, cancellationToken);

        await messagesDataManager.SendMessage(userName, $"{nameof(CreateBackup)} finished", cancellationToken);
        return result.Match<BackupFileParameters, Results<Ok<BackupFileParameters>, BadRequest<Error[]>>>(
            success => TypedResults.Ok(success), failure => TypedResults.BadRequest(failure.Error.ToErrorArray()));
    }

    // POST api/database/executecommand/{databaseName}
    private static async Task<Results<Ok, BadRequest<Error[]>>> ExecuteCommand([FromRoute] string databaseName,
        ICurrentUserByApiKey currentUserByApiKey, [FromBody] string? commandText,
        ICommandHandler<ExecuteCommandRequestCommand> handler, IMessagesDataManager messagesDataManager,
        CancellationToken cancellationToken = default)
    {
        string userName = currentUserByApiKey.Name;
        await messagesDataManager.SendMessage(userName, $"{nameof(ExecuteCommand)} started", cancellationToken);
        Debug.WriteLine($"Call {nameof(ExecuteCommandCommandHandler)} from {nameof(ExecuteCommand)}");

        //ExecuteCommandCommandRequest
        var command = ExecuteCommandRequestCommand.Create(databaseName, commandText, userName);
        Result result = await handler.Handle(command, cancellationToken);

        await messagesDataManager.SendMessage(userName, $"{nameof(ExecuteCommand)} finished", cancellationToken);
        return result.Match<Results<Ok, BadRequest<Error[]>>>(() => TypedResults.Ok(),
            failure => TypedResults.BadRequest(failure.Error.ToErrorArray()));
    }

    // GET api/database/getdatabaseconnectionnames
    private static async Task<Results<Ok<string[]>, BadRequest<Error[]>>> GetDatabaseConnectionNames(
        ICurrentUserByApiKey currentUserByApiKey,
        ICommandHandler<GetDatabaseConnectionNamesRequestCommand, string[]> handler,
        IMessagesDataManager messagesDataManager, CancellationToken cancellationToken = default)
    {
        string userName = currentUserByApiKey.Name;
        await messagesDataManager.SendMessage(userName, $"{nameof(GetDatabaseConnectionNames)} started",
            cancellationToken);
        Debug.WriteLine(
            $"Call {nameof(GetDatabaseConnectionNamesCommandHandler)} from {nameof(GetDatabaseConnectionNames)}");

        //GetDatabaseConnectionNamesCommandRequest
        var command = GetDatabaseConnectionNamesRequestCommand.Create(userName);
        Result<string[]> result = await handler.Handle(command, cancellationToken);

        await messagesDataManager.SendMessage(userName, $"{nameof(GetDatabaseConnectionNames)} finished",
            cancellationToken);
        return result.Match<string[], Results<Ok<string[]>, BadRequest<Error[]>>>(success => TypedResults.Ok(success),
            failure => TypedResults.BadRequest(failure.Error.ToErrorArray()));
    }

    // GET api/database/getdatabasefolderssetnames
    private static async Task<Results<Ok<string[]>, BadRequest<Error[]>>> GetDatabaseFoldersSetNames(
        ICurrentUserByApiKey currentUserByApiKey,
        ICommandHandler<GetDatabaseFoldersSetNamesRequestCommand, string[]> handler,
        IMessagesDataManager messagesDataManager, CancellationToken cancellationToken = default)
    {
        string userName = currentUserByApiKey.Name;
        await messagesDataManager.SendMessage(userName, $"{nameof(GetDatabaseFoldersSetNames)} started",
            cancellationToken);
        Debug.WriteLine(
            $"Call {nameof(GetDatabaseFoldersSetNamesCommandHandler)} from {nameof(GetDatabaseFoldersSetNames)}");

        //GetDatabaseFoldersSetsCommandRequest
        var command = GetDatabaseFoldersSetNamesRequestCommand.Create(userName);
        Result<string[]> result = await handler.Handle(command, cancellationToken);

        await messagesDataManager.SendMessage(userName, $"{nameof(GetDatabaseFoldersSetNames)} finished",
            cancellationToken);
        return result.Match<string[], Results<Ok<string[]>, BadRequest<Error[]>>>(success => TypedResults.Ok(success),
            failure => TypedResults.BadRequest(failure.Error.ToErrorArray()));
    }

    // GET api/database/getdatabasenames
    private static async Task<Results<Ok<DatabaseInfoModel[]>, BadRequest<Error[]>>> GetDatabaseNames(
        ICurrentUserByApiKey currentUserByApiKey,
        ICommandHandler<GetDatabaseNamesRequestCommand, DatabaseInfoModel[]> handler,
        IMessagesDataManager messagesDataManager, CancellationToken cancellationToken = default)
    {
        string userName = currentUserByApiKey.Name;
        await messagesDataManager.SendMessage(userName, $"{nameof(GetDatabaseNames)} started", cancellationToken);
        Debug.WriteLine($"Call {nameof(GetDatabaseNamesCommandHandler)} from {nameof(GetDatabaseNames)}");

        //GetDatabaseNamesCommandRequest
        var command = GetDatabaseNamesRequestCommand.Create(userName);
        Result<DatabaseInfoModel[]> result = await handler.Handle(command, cancellationToken);

        await messagesDataManager.SendMessage(userName, $"{nameof(GetDatabaseNames)} finished", cancellationToken);
        return result.Match<DatabaseInfoModel[], Results<Ok<DatabaseInfoModel[]>, BadRequest<Error[]>>>(
            success => TypedResults.Ok(success), failure => TypedResults.BadRequest(failure.Error.ToErrorArray()));
    }

    // GET api/database/isdatabaseexists/{databaseName}
    private static async Task<Results<Ok<bool>, BadRequest<Error[]>>> IsDatabaseExists([FromRoute] string databaseName,
        ICurrentUserByApiKey currentUserByApiKey, ICommandHandler<IsDatabaseExistsRequestCommand, bool> handler,
        IMessagesDataManager messagesDataManager, CancellationToken cancellationToken = default)
    {
        string userName = currentUserByApiKey.Name;
        await messagesDataManager.SendMessage(userName, $"{nameof(IsDatabaseExists)} started", cancellationToken);
        Debug.WriteLine($"Call {nameof(IsDatabaseExistsCommandHandler)} from {nameof(IsDatabaseExists)}");

        //IsDatabaseExistsCommandRequest

        var command = IsDatabaseExistsRequestCommand.Create(databaseName, userName);
        Result<bool> result = await handler.Handle(command, cancellationToken);

        await messagesDataManager.SendMessage(userName, $"{nameof(IsDatabaseExists)} finished", cancellationToken);
        return result.Match<bool, Results<Ok<bool>, BadRequest<Error[]>>>(success => TypedResults.Ok(success),
            failure => TypedResults.BadRequest(failure.Error.ToErrorArray()));
    }

    // POST api/database/recompileprocedures/{databaseName}
    private static async Task<Results<Ok, BadRequest<Error[]>>> RecompileProcedures([FromRoute] string databaseName,
        ICurrentUserByApiKey currentUserByApiKey, ICommandHandler<RecompileProceduresRequestCommand> handler,
        IMessagesDataManager messagesDataManager, CancellationToken cancellationToken = default)
    {
        string userName = currentUserByApiKey.Name;
        await messagesDataManager.SendMessage(userName, $"{nameof(RecompileProcedures)} started", cancellationToken);
        Debug.WriteLine($"Call {nameof(RecompileProceduresCommandHandler)} from {nameof(RecompileProcedures)}");

        //RecompileProceduresCommandRequest

        var command = RecompileProceduresRequestCommand.Create(databaseName, userName);
        Result result = await handler.Handle(command, cancellationToken);

        await messagesDataManager.SendMessage(userName, $"{nameof(RecompileProcedures)} finished", cancellationToken);
        return result.Match<Results<Ok, BadRequest<Error[]>>>(() => TypedResults.Ok(),
            failure => TypedResults.BadRequest(failure.Error.ToErrorArray()));
    }

    // PUT restorebackup/{databaseName}/{dbServerFoldersSetName}
    private static async Task<Results<Ok, BadRequest<Error[]>>> RestoreBackup([FromRoute] string databaseName,
        [FromRoute] string dbServerFoldersSetName, ICurrentUserByApiKey currentUserByApiKey,
        [FromBody] RestoreBackupRequest? request, ICommandHandler<RestoreBackupCommandRequestCommand> handler,
        IMessagesDataManager messagesDataManager, CancellationToken cancellationToken = default)
    {
        string userName = currentUserByApiKey.Name;
        await messagesDataManager.SendMessage(userName, $"{nameof(RestoreBackup)} started", cancellationToken);
        Debug.WriteLine($"Call {nameof(RestoreBackupCommandHandler)} from {nameof(RestoreBackup)}");

        if (request is null)
        {
            return TypedResults.BadRequest(ApiErrors.RequestIsEmpty.ToErrorArray());
        }

        RestoreBackupCommandRequestCommand command = request.AdaptTo(databaseName, dbServerFoldersSetName, userName);

        await messagesDataManager.SendMessage(userName, $"{nameof(RestoreBackup)} handler.Handle command",
            cancellationToken);

        Result result = await handler.Handle(command, cancellationToken);

        await messagesDataManager.SendMessage(userName, $"{nameof(RestoreBackup)} finished", cancellationToken);
        return result.Match<Results<Ok, BadRequest<Error[]>>>(() => TypedResults.Ok(),
            failure => TypedResults.BadRequest(failure.Error.ToErrorArray()));
    }

    // GET api/database/testconnection/{databaseName?}
    private static async Task<Results<Ok, BadRequest<Error[]>>> TestConnection([FromRoute] string? databaseName,
        ICurrentUserByApiKey currentUserByApiKey, ICommandHandler<TestConnectionRequestCommand> handler,
        IMessagesDataManager messagesDataManager, CancellationToken cancellationToken = default)
    {
        string userName = currentUserByApiKey.Name;
        await messagesDataManager.SendMessage(userName, $"{nameof(TestConnection)} started", cancellationToken);
        Debug.WriteLine($"Call {nameof(TestConnectionCommandHandler)} from {nameof(TestConnection)}");

        //TestConnectionCommandRequest

        var command = TestConnectionRequestCommand.Create(databaseName, userName);
        Result result = await handler.Handle(command, cancellationToken);

        await messagesDataManager.SendMessage(userName, $"{nameof(TestConnection)} finished", cancellationToken);
        return result.Match<Results<Ok, BadRequest<Error[]>>>(() => TypedResults.Ok(),
            failure => TypedResults.BadRequest(failure.Error.ToErrorArray()));
    }

    // POST api/database/changedatabaserecoverymodel/{databaseName}/{databaseRecoveryModel}
    private static async Task<Results<Ok, BadRequest<Error[]>>> ChangeDatabaseRecoveryModel(
        [FromRoute] string databaseName, [FromRoute] EDatabaseRecoveryModel databaseRecoveryModel,
        ICurrentUserByApiKey currentUserByApiKey,
        ICommandHandler<ChangeDatabaseRecoveryModelRequestCommand> handler,
        IMessagesDataManager messagesDataManager, CancellationToken cancellationToken = default)
    {
        string userName = currentUserByApiKey.Name;
        await messagesDataManager.SendMessage(userName, $"{nameof(ChangeDatabaseRecoveryModel)} started",
            cancellationToken);
        Debug.WriteLine(
            $"Call {nameof(ChangeDatabaseRecoveryModelCommandHandler)} from {nameof(ChangeDatabaseRecoveryModel)}");

        var command = ChangeDatabaseRecoveryModelRequestCommand.Create(databaseName, databaseRecoveryModel, userName);
        Result result = await handler.Handle(command, cancellationToken);

        await messagesDataManager.SendMessage(userName, $"{nameof(ChangeDatabaseRecoveryModel)} finished",
            cancellationToken);
        return result.Match<Results<Ok, BadRequest<Error[]>>>(() => TypedResults.Ok(),
            failure => TypedResults.BadRequest(failure.Error.ToErrorArray()));
    }

    // POST api/database/updatestatistics/{databaseName}
    private static async Task<Results<Ok, BadRequest<Error[]>>> UpdateStatistics([FromRoute] string databaseName,
        ICurrentUserByApiKey currentUserByApiKey, ICommandHandler<UpdateStatisticsRequestCommand> handler,
        IMessagesDataManager messagesDataManager, CancellationToken cancellationToken = default)
    {
        string userName = currentUserByApiKey.Name;
        await messagesDataManager.SendMessage(userName, $"{nameof(UpdateStatistics)} started", cancellationToken);
        Debug.WriteLine($"Call {nameof(UpdateStatisticsCommandHandler)} from {nameof(UpdateStatistics)}");

        //UpdateStatisticsCommandRequest

        var command = UpdateStatisticsRequestCommand.Create(databaseName, userName);
        Result result = await handler.Handle(command, cancellationToken);

        await messagesDataManager.SendMessage(userName, $"{nameof(UpdateStatistics)} finished", cancellationToken);
        return result.Match<Results<Ok, BadRequest<Error[]>>>(() => TypedResults.Ok(),
            failure => TypedResults.BadRequest(failure.Error.ToErrorArray()));
    }
}
