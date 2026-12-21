using AppraisalFunctions.Services;
using AppraisalFunctions.Validation;
using FluentValidation;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureServices(services =>
    {
        services.AddValidatorsFromAssemblyContaining<AppraisalSubmissionValidator>();
        services.AddSingleton<IAppraisalSubmissionService, AppraisalSubmissionService>();
    })
    .Build();

host.Run();
