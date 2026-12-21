namespace EA.Iws.Api.Client.HttpClients
{
    using Serilog;
    using System;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Security.Cryptography.X509Certificates;

    public class HttpClientWrapperFactory : IHttpClientWrapperFactory
    {
        private static readonly TimeSpan AuthorizedClientTimeout = TimeSpan.FromSeconds(15);

        public IHttpClientWrapper CreateHttpClient(string baseUrl, HttpClientHandlerConfig config, ILogger logger)
        {
            return CreateHttpClientInternal(baseUrl, config, logger);
        }

        public IHttpClientWrapper CreateHttpClientWithCertificate(string baseUrl, HttpClientHandlerConfig config, ILogger logger, X509Certificate2 certificate)
        {
            return CreateHttpClientInternal(baseUrl, config, logger, certificate);
        }

        public IHttpClientWrapper CreateHttpClientWithAuthorization(string baseUrl, HttpClientHandlerConfig config, ILogger logger, string scheme, string parameter)
        {
            var handler = HttpClientHandlerFactory.Create(config);
            var httpClient = new HttpClient(handler)
            {
                BaseAddress = new Uri(EnsureTrailingSlash(baseUrl)),

                // Pages wait on these calls, so an unresponsive service must not hold them for
                // the 100 second default.
                Timeout = AuthorizedClientTimeout
            };
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(scheme, parameter);
            return new HttpClientWrapper(httpClient, logger);
        }

        private static IHttpClientWrapper CreateHttpClientInternal(string baseUrl, HttpClientHandlerConfig config, ILogger logger, X509Certificate2 certificate = null)
        {
            var handler = HttpClientHandlerFactory.Create(config);
            if (certificate != null)
            {
                handler.ClientCertificates.Add(certificate);
            }
            var httpClient = new HttpClient(handler)
            {
                BaseAddress = new Uri(EnsureTrailingSlash(baseUrl))
            };
            return new HttpClientWrapper(httpClient, logger);
        }

        private static string EnsureTrailingSlash(string url)
        {
            return url.EndsWith("/") ? url : url + "/";
        }
    }
}
