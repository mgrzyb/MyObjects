using Microsoft.Extensions.Logging;

namespace MyObjects.Functions;

public class FunctionPipelineLoggingDecorator<T>(IFunctionPipeline<T, IHttpFunctionResult> innerPipeline, ILogger<FunctionPipelineLoggingDecorator<T>> logger)
    : IFunctionPipeline<T, IHttpFunctionResult>
{

    public async Task<IHttpFunctionResult> Run(T context, Func<Task<IHttpFunctionResult>> action)
    {
        try
        {
            return await innerPipeline.Run(context, action);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while executing the function pipeline.");
            throw;
        }
    }
}