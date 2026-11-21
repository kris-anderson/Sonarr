using System;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Http;
using NzbDrone.Core.Download.Clients;
using NzbDrone.Core.Download.Clients.QBittorrent;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Download.DownloadClientTests.QBittorrentTests
{
    [TestFixture]
    public class QBittorrentProxyV2Fixture : CoreTest<QBittorrentProxyV2>
    {
        private QBittorrentSettings _settings;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<ICacheManager>(Mocker.Resolve<CacheManager>());

            _settings = new QBittorrentSettings
            {
                Host = "127.0.0.1",
                Port = 8080,
                ApiKey = "apikey"
            };
        }

        private void GivenCredentials()
        {
            _settings.ApiKey = null;
            _settings.Username = "admin";
            _settings.Password = "pass";
        }

        private void GivenLoginSucceeds()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.Is<HttpRequest>(r => r.Url.FullUri.Contains("/api/v2/auth/login"))))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), "Ok."));
        }

        private void GivenRequestsThrow(Exception exception)
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.Is<HttpRequest>(r => !r.Url.FullUri.Contains("/api/v2/auth/login"))))
                  .Throws(exception);
        }

        private void GivenLoginThrows(Exception exception)
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.Is<HttpRequest>(r => r.Url.FullUri.Contains("/api/v2/auth/login"))))
                  .Throws(exception);
        }

        private static Exception ConnectionRefused()
        {
            return new HttpRequestException("Connection refused (127.0.0.1:8080)", new SocketException((int)SocketError.ConnectionRefused));
        }

        private static Exception TimedOut()
        {
            return new WebException("Http request timed out", WebExceptionStatus.Timeout);
        }

        [Test]
        public void should_throw_unavailable_when_connection_is_refused_using_api_key()
        {
            GivenRequestsThrow(ConnectionRefused());

            Assert.Throws<DownloadClientUnavailableException>(() => Subject.GetTorrents(_settings));
        }

        [Test]
        public void should_throw_unavailable_when_request_times_out_using_api_key()
        {
            GivenRequestsThrow(TimedOut());

            Assert.Throws<DownloadClientUnavailableException>(() => Subject.GetTorrents(_settings));
        }

        [Test]
        public void should_throw_unavailable_when_connection_is_refused_using_credentials()
        {
            GivenCredentials();
            GivenLoginSucceeds();
            GivenRequestsThrow(ConnectionRefused());

            Assert.Throws<DownloadClientUnavailableException>(() => Subject.GetTorrents(_settings));
        }

        [Test]
        public void should_throw_unavailable_when_connection_is_refused_while_logging_in()
        {
            GivenCredentials();
            GivenLoginThrows(ConnectionRefused());

            Assert.Throws<DownloadClientUnavailableException>(() => Subject.GetTorrents(_settings));
        }

        [Test]
        public void should_throw_unavailable_when_connection_is_refused_while_checking_api_version()
        {
            GivenRequestsThrow(ConnectionRefused());

            Assert.Throws<DownloadClientUnavailableException>(() => Subject.IsApiSupported(_settings));
        }

        [Test]
        public void should_throw_download_client_exception_when_qbittorrent_returns_an_error()
        {
            var request = new HttpRequest("http://127.0.0.1:8080/api/v2/torrents/info");
            var response = new HttpResponse(request, new HttpHeader(), Array.Empty<byte>(), HttpStatusCode.InternalServerError);

            GivenRequestsThrow(new HttpException(request, response));

            Assert.Throws<DownloadClientException>(() => Subject.GetTorrents(_settings));
        }
    }
}
