namespace MyObjects.Functions;

class ConvertInvalidReferenceToNotFoundDecorator<TContext>(
    IFunctionPipeline<TContext, IHttpFunctionResult> innerPipeline)
    : IFunctionPipeline<TContext, IHttpFunctionResult>
{
    public async Task<IHttpFunctionResult> Run(TContext context, Func<Task<IHttpFunctionResult>> action)
    {
        try
        {
            return await innerPipeline.Run(context, action);
        }
        catch (InvalidReferenceException e)
        {
            return Http.NotFound();
        }
    }
}