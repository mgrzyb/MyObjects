using System.Net;
using Microsoft.Azure.Functions.Worker.Http;

namespace MyObjects.Functions;

public interface IHttpFunctionResult
{
    Task<HttpResponseData> CreateResponse(HttpRequestData req);
}

public static class Http
{
    public static HttpNoContent NoContent(IReadOnlyDictionary<string, string>? headers = null)
    {
        return new HttpNoContent(headers);
    }
    
    public static HttpOk<T> Ok<T>(T value, IReadOnlyDictionary<string, string>? headers = null)
    {
        return new HttpOk<T>(value);
    }
    
    public static HttpCreated Created(string location)
    {
        return new HttpCreated(location);
    }

    public static HttpCreated<T> Created<T>(string location, T value)
    {
        return new HttpCreated<T>(location, value);
    }
    
    public static HttpConflict Conflict()
    {
        return new HttpConflict();
    }
    
    public static HttpUnauthorized Unauthorized()
    {
        return new HttpUnauthorized();
    }
    
    public static HttpNotFound NotFound()
    {
        return new HttpNotFound();
    }
    
    public static HttpBadRequest BadRequest(string? message = null)
    {
        return new HttpBadRequest(message);
    }

    public static HttpForbidden Forbidden()
    {
        return new HttpForbidden();
    }
}

public abstract class HttpFunctionResult(IReadOnlyDictionary<string, string>? headers = null)
{
    protected HttpResponseData CreateResponse(HttpRequestData req, HttpStatusCode statusCode)
    {
        var response = req.CreateResponse(statusCode);

        if (headers != null)
        {
            foreach (var header in headers)
            {
                response.Headers.Add(header.Key, header.Value);
            }
        }

        return response;
    }
}

public class HttpNoContent(IReadOnlyDictionary<string, string>? headers = null)
    : HttpFunctionResult(headers), IHttpFunctionResult
{
    public Task<HttpResponseData> CreateResponse(HttpRequestData req)
    {
        return Task.FromResult(this.CreateResponse(req, HttpStatusCode.NoContent));
    }
}

public class HttpOk<T>(T value, IReadOnlyDictionary<string, string>? headers = null)
    : HttpFunctionResult(headers), IHttpFunctionResult
{
    public async Task<HttpResponseData> CreateResponse(HttpRequestData req)
    {
        var response = this.CreateResponse(req, HttpStatusCode.OK);
        response.Headers.Add("Content-Type", "application/json");
        var serializer = (IHttpBodySerializer)req.FunctionContext.InstanceServices.GetService(typeof(IHttpBodySerializer));
        await serializer.Serialize(value, response.Body);
        return response;   
    }
}

public class HttpCreated(string location, IReadOnlyDictionary<string, string>? headers = null)
    : HttpFunctionResult(headers), IHttpFunctionResult
{
    public Task<HttpResponseData> CreateResponse(HttpRequestData req)
    {
        var response = this.CreateResponse(req, HttpStatusCode.Created);
        response.Headers.Add("Location", location);
        return Task.FromResult(response);
    }
}

public class HttpCreated<T>(string location, T value, IReadOnlyDictionary<string, string>? headers = null) : HttpFunctionResult(headers), IHttpFunctionResult
{
    public async Task<HttpResponseData> CreateResponse(HttpRequestData req)
    {
        var response = this.CreateResponse(req, HttpStatusCode.Created);
        response.Headers.Add("Location", location);
        response.Headers.Add("Content-Type", "application/json");
        var serializer = (IHttpBodySerializer)req.FunctionContext.InstanceServices.GetService(typeof(IHttpBodySerializer));
        await serializer.Serialize(value, response.Body);
        return response;
    }   
}

public class _Http40x_(IReadOnlyDictionary<string, string>? headers = null) : HttpFunctionResult(headers)
{
}

public class HttpConflict(IReadOnlyDictionary<string, string>? headers = null)
    : _Http40x_(headers), IHttpFunctionResult
{
    public Task<HttpResponseData> CreateResponse(HttpRequestData req)
    {
        return Task.FromResult(this.CreateResponse(req, HttpStatusCode.Conflict));
    }
}

public class HttpUnauthorized(IReadOnlyDictionary<string, string>? headers = null)
    : _Http40x_(headers), IHttpFunctionResult
 {
     public Task<HttpResponseData> CreateResponse(HttpRequestData req)
     {
         return Task.FromResult(this.CreateResponse(req, HttpStatusCode.Unauthorized));   
     }
 }

public class HttpNotFound(IReadOnlyDictionary<string, string>? headers = null)
    : _Http40x_(headers), IHttpFunctionResult
 {
     public Task<HttpResponseData> CreateResponse(HttpRequestData req)
     {
         return Task.FromResult(this.CreateResponse(req, HttpStatusCode.NotFound));
     }
 }

public class HttpBadRequest(string? message = null, IReadOnlyDictionary<string, string>? headers = null)
    : _Http40x_(headers), IHttpFunctionResult
{
    public string? Message { get; } = message;
     
     public async Task<HttpResponseData> CreateResponse(HttpRequestData req)
     {
         var response = this.CreateResponse(req, HttpStatusCode.BadRequest);
         if (String.IsNullOrEmpty(this.Message)) 
             return response;
         
         response.Headers.Add("Content-Type", "application/json");
         var serializer = (IHttpBodySerializer)req.FunctionContext.InstanceServices.GetService(typeof(IHttpBodySerializer));
         await serializer.Serialize(new HttpErrorBody { Message = this.Message }, response.Body);

         return response;
     }
 }

public class HttpForbidden(IReadOnlyDictionary<string, string>? headers = null)
    : _Http40x_(headers), IHttpFunctionResult
{
    public Task<HttpResponseData> CreateResponse(HttpRequestData req)
    {
        return Task.FromResult(this.CreateResponse(req, HttpStatusCode.Forbidden));
    }   
}

public class HttpErrorBody
{
    public string Message { get; set; }
}