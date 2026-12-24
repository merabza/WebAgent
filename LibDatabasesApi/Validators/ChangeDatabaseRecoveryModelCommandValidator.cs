using FluentValidation;
using LibDatabasesApi.CommandRequests;
using WebAgentShared.LibProjectsApi.Validators;

namespace LibDatabasesApi.Validators;

// ReSharper disable once UnusedType.Global
public sealed class ChangeDatabaseRecoveryModelCommandValidator
    : AbstractValidator<ChangeDatabaseRecoveryModelRequestCommand>
{
    public ChangeDatabaseRecoveryModelCommandValidator()
    {
        RuleFor(x => x.DatabaseName).FileName();
        RuleFor(x => x.DatabaseRecoveryModel).IsInEnum();
    }
}
