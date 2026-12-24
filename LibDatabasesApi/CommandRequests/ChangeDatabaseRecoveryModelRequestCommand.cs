using DatabaseTools.DbTools;
using SystemTools.Application.Abstractions.Messaging;

namespace LibDatabasesApi.CommandRequests;

public sealed class ChangeDatabaseRecoveryModelRequestCommand : ICommand
{
    public ChangeDatabaseRecoveryModelRequestCommand(string databaseName, EDatabaseRecoveryModel databaseRecoveryModel,
        string? userName)
    {
        DatabaseName = databaseName;
        DatabaseRecoveryModel = databaseRecoveryModel;
        UserName = userName;
    }

    public string DatabaseName { get; set; }
    public EDatabaseRecoveryModel DatabaseRecoveryModel { get; set; }
    public string? UserName { get; set; }

    public static ChangeDatabaseRecoveryModelRequestCommand Create(string databaseName,
        EDatabaseRecoveryModel databaseRecoveryModel, string? userName)
    {
        return new ChangeDatabaseRecoveryModelRequestCommand(databaseName, databaseRecoveryModel, userName);
    }
}
