using System;
using System.Threading.Tasks;
using HotChocolate.AzureFunctions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker.Http;
using MyObjects.Functions;

namespace MyObjects.Demo.Functions.Api;

public partial class GraphQLFunctions : HttpFunctions
{
    private readonly IServiceProvider serviceProvider;
    private readonly IGraphQLRequestExecutor executor;

    public GraphQLFunctions(IDependencies dependencies, IServiceProvider serviceProvider, IGraphQLRequestExecutor executor) : base(dependencies)
    {
        this.executor = executor;
        this.serviceProvider = serviceProvider;
    }

    [HttpGet][HttpPost][Route("graphql/{*rest}")]
    public Task<HttpResponseData> GraphQL(HttpRequestData req)
    {
        return this.executor.ExecuteAsync(req);
    }
}