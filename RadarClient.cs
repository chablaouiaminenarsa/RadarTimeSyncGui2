using System.Net.Http;
using System.Text;
using System.Xml.Linq;

namespace RadarTimeSync.GUI
{
    /// <summary>
    /// Handles all SOAP communication with the radar device.
    /// </summary>
    public class RadarClient : IDisposable
    {
        private readonly HttpClient _http;
        private readonly string _radarUrl;
        private readonly string _soapAction;
        private readonly string _password;
        private readonly string _radarIp;
        private string _sid = "";

        public RadarClient(RadarSettings settings)
        {
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            _radarUrl = $"http://{settings.RadarAddress}:{settings.Port}/soap";
            _soapAction = "http://www.robot.de/SmartCamera";
            _password = settings.Password;
            _radarIp = settings.RadarAddress;
        }

        // ── Session ──────────────────────────────────────────────────────────

        public async Task OpenSessionAsync(bool force = true)
        {
            string forceStr = force ? "true" : "false";
            string xml = $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<SOAP-ENV:Envelope xmlns:SOAP-ENV=""http://schemas.xmlsoap.org/soap/envelope/""
    xmlns:SOAP-ENC=""http://schemas.xmlsoap.org/soap/encoding/""
    xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance""
    xmlns:xsd=""http://www.w3.org/2001/XMLSchema""
    xmlns:xs=""http://www.robot.de/SmartCamera/xs.xsd""
    xmlns:SC1=""http://www.robot.de/SmartCamera"">
    <SOAP-ENV:Body SOAP-ENV:encodingStyle=""http://schemas.xmlsoap.org/soap/encoding/"" id=""_0"">
        <SC1:openSession>
            <version xsi:type=""SC1:versionType"">
                <major>5</major>
                <minor>6</minor>
            </version>
            <client xsi:type=""SC1:clientType"">
                <name>admin</name>
                <group></group>
                <password>{_password}</password>
                <force>{forceStr}</force>
                <application>scgui</application>
                <version>5.00</version>
            </client>
        </SC1:openSession>
    </SOAP-ENV:Body>
</SOAP-ENV:Envelope>";

            string response = await SendSoapAsync(xml);
            var xdoc = XDocument.Parse(response);

            var fault = xdoc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Fault");
            if (fault != null)
            {
                string fs = fault.Descendants().FirstOrDefault(e => e.Name.LocalName == "faultstring")?.Value?.Trim() ?? "Unknown fault";
                string number = fault.Descendants().FirstOrDefault(e => e.Name.LocalName == "number")?.Value?.Trim() ?? "";
                throw new InvalidOperationException($"openSession failed: {fs}{(string.IsNullOrEmpty(number) ? "" : $" ({number})")}");
            }

            var sid = xdoc.Descendants().FirstOrDefault(e => e.Name.LocalName == "sid")
                      ?? throw new InvalidOperationException("openSessionResponse did not contain <sid>.");
            _sid = sid.Value.Trim();
        }

        // ── Get Time ─────────────────────────────────────────────────────────

        public async Task<DateTime> GetRadarTimeAsync()
        {
            string xml = $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<SOAP-ENV:Envelope xmlns:SOAP-ENV=""http://schemas.xmlsoap.org/soap/envelope/""
    xmlns:SOAP-ENC=""http://schemas.xmlsoap.org/soap/encoding/""
    xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance""
    xmlns:xsd=""http://www.w3.org/2001/XMLSchema""
    xmlns:xs=""http://www.robot.de/SmartCamera/xs.xsd""
    xmlns:SC1=""http://www.robot.de/SmartCamera"">
    <SOAP-ENV:Body SOAP-ENV:encodingStyle=""http://schemas.xmlsoap.org/soap/encoding/"" id=""_0"">
        <SC1:getSystemTime>
            <sid>{_sid}</sid>
        </SC1:getSystemTime>
    </SOAP-ENV:Body>
</SOAP-ENV:Envelope>";

            string response = await SendSoapAsync(xml);
            var xdoc = XDocument.Parse(response);

            var dateEl = xdoc.Descendants().FirstOrDefault(e => e.Name.LocalName == "date")
                         ?? throw new InvalidOperationException("Could not find <date> in response.");
            var timeEl = xdoc.Descendants()
                             .FirstOrDefault(e => e.Name.LocalName == "time" && !e.HasElements)
                         ?? throw new InvalidOperationException("Could not find inner <time> in response.");

            string dateStr = dateEl.Value.Trim();
            string timeStr = timeEl.Value.Trim();

            if (!DateTime.TryParse($"{dateStr} {timeStr}", out var radarTime))
                throw new InvalidOperationException($"Could not parse radar time: '{dateStr} {timeStr}'");

            return radarTime;
        }

        // ── System Parameters ────────────────────────────────────────────────

        public async Task<(string Netmask, string Gateway, string Ntp, string RecordAddress, string RecordPort)> GetNetworkConfigAsync()
        {
            string xml = $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<SOAP-ENV:Envelope xmlns:SOAP-ENV=""http://schemas.xmlsoap.org/soap/envelope/""
    xmlns:SOAP-ENC=""http://schemas.xmlsoap.org/soap/encoding/""
    xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance""
    xmlns:xsd=""http://www.w3.org/2001/XMLSchema""
    xmlns:xs=""http://www.robot.de/SmartCamera/xs.xsd""
    xmlns:SC1=""http://www.robot.de/SmartCamera"">
    <SOAP-ENV:Body SOAP-ENV:encodingStyle=""http://schemas.xmlsoap.org/soap/encoding/"" id=""_0"">
        <SC1:getSystemParameter>
            <sid>{_sid}</sid>
        </SC1:getSystemParameter>
    </SOAP-ENV:Body>
</SOAP-ENV:Envelope>";

            string response = await SendSoapAsync(xml);
            var xdoc = XDocument.Parse(response);

            var networkEl = xdoc.Descendants().FirstOrDefault(e => e.Name.LocalName == "network")
                            ?? throw new InvalidOperationException("Could not find <network> in getSystemParameterResponse.");

            string netmask       = networkEl.Elements().FirstOrDefault(e => e.Name.LocalName == "netmask")?.Value.Trim()
                                  ?? throw new InvalidOperationException("<netmask> missing from getSystemParameterResponse.");
            string gateway       = networkEl.Elements().FirstOrDefault(e => e.Name.LocalName == "gateway")?.Value.Trim()
                                  ?? throw new InvalidOperationException("<gateway> missing from getSystemParameterResponse.");
            string ntp           = networkEl.Elements().FirstOrDefault(e => e.Name.LocalName == "ntp")?.Value.Trim()
                                  ?? throw new InvalidOperationException("<ntp> missing from getSystemParameterResponse.");
            string recordAddress = networkEl.Elements().FirstOrDefault(e => e.Name.LocalName == "recordAddress")?.Value.Trim()
                                  ?? throw new InvalidOperationException("<recordAddress> missing from getSystemParameterResponse.");
            string recordPort    = networkEl.Elements().FirstOrDefault(e => e.Name.LocalName == "recordPort")?.Value.Trim()
                                  ?? throw new InvalidOperationException("<recordPort> missing from getSystemParameterResponse.");

            return (netmask, gateway, ntp, recordAddress, recordPort);
        }

        // ── Set Time Source ──────────────────────────────────────────────────

        public async Task SetTimeSourceNoneAsync()
        {
            var config = await GetNetworkConfigAsync();
            await SendSoapAsync(BuildSetSystemParamXml("timeSourceNone", config.Netmask, config.Gateway, config.Ntp, config.RecordAddress, config.RecordPort));
        }

        public async Task SetTimeSourceNtpAsync()
        {
            var config = await GetNetworkConfigAsync();
            await SendSoapAsync(BuildSetSystemParamXml("timeSourceNTP", config.Netmask, config.Gateway, config.Ntp, config.RecordAddress, config.RecordPort));
        }

        private string BuildSetSystemParamXml(string source, string netmask, string gateway, string ntp, string recordAddress, string recordPort) => $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<SOAP-ENV:Envelope xmlns:SOAP-ENV=""http://schemas.xmlsoap.org/soap/envelope/""
    xmlns:SOAP-ENC=""http://schemas.xmlsoap.org/soap/encoding/""
    xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance""
    xmlns:xsd=""http://www.w3.org/2001/XMLSchema""
    xmlns:xs=""http://www.robot.de/SmartCamera/xs.xsd""
    xmlns:SC1=""http://www.robot.de/SmartCamera"">
    <SOAP-ENV:Body SOAP-ENV:encodingStyle=""http://schemas.xmlsoap.org/soap/encoding/"" id=""_0"">
        <SC1:setSystemParameter>
            <sid>{_sid}</sid>
            <system xsi:type=""SC1:systemType"">
                <site xsi:type=""SC1:siteType"">siteStationary</site>
            </system>
            <locale xsi:type=""SC1:localeType"">
                <source xsi:type=""SC1:timeSourceType"">{source}</source>
                <zone xsi:type=""SC1:timeZoneType"">
                    <continent>Africa</continent>
                    <country>Morocco</country>
                    <city>Casablanca</city>
                </zone>
                <speedUnit xsi:type=""SC1:speedUnitType"">speedUnitKMH</speedUnit>
                <timeFormat xsi:type=""SC1:timeFormatType"">timeFormat24</timeFormat>
                <dateFormat xsi:type=""SC1:dateFormatType"">dateFormatDE</dateFormat>
            </locale>
            <network xsi:type=""SC1:networkType"">
                <address xsi:type=""SC1:ipv4Type"">{_radarIp}</address>
                <netmask xsi:type=""SC1:ipv4Type"">{netmask}</netmask>
                <gateway xsi:type=""SC1:ipv4Type"">{gateway}</gateway>
                <ntp xsi:type=""SC1:ipv4Type"">{ntp}</ntp>
                <recordAddress xsi:type=""SC1:ipv4Type"">{recordAddress}</recordAddress>
                <recordPort>{recordPort}</recordPort>
            </network>
        </SC1:setSystemParameter>
    </SOAP-ENV:Body>
</SOAP-ENV:Envelope>";

        // ── System Mode ──────────────────────────────────────────────────────

        public async Task<string> GetSystemModeAsync()
        {
            string xml = $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<SOAP-ENV:Envelope xmlns:SOAP-ENV=""http://schemas.xmlsoap.org/soap/envelope/""
    xmlns:SOAP-ENC=""http://schemas.xmlsoap.org/soap/encoding/""
    xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance""
    xmlns:xsd=""http://www.w3.org/2001/XMLSchema""
    xmlns:xs=""http://www.robot.de/SmartCamera/xs.xsd""
    xmlns:SC1=""http://www.robot.de/SmartCamera"">
    <SOAP-ENV:Body SOAP-ENV:encodingStyle=""http://schemas.xmlsoap.org/soap/encoding/"" id=""_0"">
        <SC1:getSystemMode>
            <sid>{_sid}</sid>
        </SC1:getSystemMode>
    </SOAP-ENV:Body>
</SOAP-ENV:Envelope>";

            string response = await SendSoapAsync(xml);
            var xdoc = XDocument.Parse(response);

            var modeEl = xdoc.Descendants().FirstOrDefault(e => e.Name.LocalName == "mode")
                         ?? throw new InvalidOperationException("Could not find <mode> in getSystemModeResponse.");
            return modeEl.Value.Trim();
        }

        public async Task SetSystemModeAsync(string mode)
        {
            string xml = $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<SOAP-ENV:Envelope xmlns:SOAP-ENV=""http://schemas.xmlsoap.org/soap/envelope/""
    xmlns:SOAP-ENC=""http://schemas.xmlsoap.org/soap/encoding/""
    xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance""
    xmlns:xsd=""http://www.w3.org/2001/XMLSchema""
    xmlns:xs=""http://www.robot.de/SmartCamera/xs.xsd""
    xmlns:SC1=""http://www.robot.de/SmartCamera"">
    <SOAP-ENV:Body SOAP-ENV:encodingStyle=""http://schemas.xmlsoap.org/soap/encoding/"" id=""_0"">
        <SC1:setSystemMode>
            <sid>{_sid}</sid>
            <mode xsi:type=""SC1:systemModeType"">{mode}</mode>
        </SC1:setSystemMode>
    </SOAP-ENV:Body>
</SOAP-ENV:Envelope>";

            string response = await SendSoapAsync(xml);
            var xdoc = XDocument.Parse(response);

            var fault = xdoc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Fault");
            if (fault != null)
            {
                string fs = fault.Descendants().FirstOrDefault(e => e.Name.LocalName == "faultstring")?.Value?.Trim() ?? "Unknown fault";
                throw new InvalidOperationException($"setSystemMode failed: {fs}");
            }
        }

        // ── Self Test ────────────────────────────────────────────────────────

        public async Task RequestSelfTestAsync()
        {
            string xml = $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<SOAP-ENV:Envelope xmlns:SOAP-ENV=""http://schemas.xmlsoap.org/soap/envelope/""
    xmlns:SOAP-ENC=""http://schemas.xmlsoap.org/soap/encoding/""
    xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance""
    xmlns:xsd=""http://www.w3.org/2001/XMLSchema""
    xmlns:xs=""http://www.robot.de/SmartCamera/xs.xsd""
    xmlns:SC1=""http://www.robot.de/SmartCamera"">
    <SOAP-ENV:Body SOAP-ENV:encodingStyle=""http://schemas.xmlsoap.org/soap/encoding/"" id=""_0"">
        <SC1:requestSelfTest>
            <sid>{_sid}</sid>
        </SC1:requestSelfTest>
    </SOAP-ENV:Body>
</SOAP-ENV:Envelope>";

            string response = await SendSoapAsync(xml);
            var xdoc = XDocument.Parse(response);

            var fault = xdoc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Fault");
            if (fault != null)
            {
                string fs = fault.Descendants().FirstOrDefault(e => e.Name.LocalName == "faultstring")?.Value?.Trim() ?? "Unknown fault";
                throw new InvalidOperationException($"requestSelfTest failed: {fs}");
            }
        }

        // ── Reboot ───────────────────────────────────────────────────────────

        public Task RebootAsync() => SendSoapAsync($@"<?xml version=""1.0"" encoding=""UTF-8""?>
<SOAP-ENV:Envelope xmlns:SOAP-ENV=""http://schemas.xmlsoap.org/soap/envelope/""
    xmlns:SOAP-ENC=""http://schemas.xmlsoap.org/soap/encoding/""
    xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance""
    xmlns:xsd=""http://www.w3.org/2001/XMLSchema""
    xmlns:xs=""http://www.robot.de/SmartCamera/xs.xsd""
    xmlns:SC1=""http://www.robot.de/SmartCamera"">
    <SOAP-ENV:Body SOAP-ENV:encodingStyle=""http://schemas.xmlsoap.org/soap/encoding/"" id=""_0"">
        <SC1:reboot>
            <sid>{_sid}</sid>
            <type xsi:type=""SC1:rebootType"">rebootRestart</type>
        </SC1:reboot>
    </SOAP-ENV:Body>
</SOAP-ENV:Envelope>");

        // ── Transport ────────────────────────────────────────────────────────

        private async Task<string> SendSoapAsync(string body)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, _radarUrl);
            request.Headers.Add("SOAPAction", $"\"{_soapAction}\"");
            request.Content = new StringContent(body, Encoding.UTF8, "text/xml");

            using var response = await _http.SendAsync(request);
            string content = await response.Content.ReadAsStringAsync();

            // If the response contains a SOAP Fault, we should let it through for parsing,
            // even if the HTTP status code is a 500 error.
            if (!response.IsSuccessStatusCode && !content.Contains("SOAP-ENV:Fault"))
            {
                response.EnsureSuccessStatusCode();
            }
            return content;
        }

        public void Dispose() => _http.Dispose();
    }

    /// <summary>
    /// Connection settings for the radar device.
    /// </summary>
    public record RadarSettings(
        string RadarAddress,
        int Port,
        string Password
    );
}