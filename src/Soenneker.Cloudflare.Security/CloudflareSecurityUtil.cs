using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Kiota.Abstractions;
using Soenneker.Cloudflare.OpenApiClient.Models;
using Soenneker.Cloudflare.OpenApiClient.Zones.Item.Settings.Item;
using Soenneker.Cloudflare.Security.Abstract;
using Soenneker.Cloudflare.Utils.Client.Abstract;
using Soenneker.Extensions.String;
using Soenneker.Extensions.Task;
using Soenneker.Extensions.ValueTask;

namespace Soenneker.Cloudflare.Security;

/// <inheritdoc cref="ICloudflareSecurityUtil" />
public sealed class CloudflareSecurityUtil : ICloudflareSecurityUtil
{
    private static readonly Action<ILogger, string?, Exception?> _logGetSecurityLevel =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Getting security level settings for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logGetSecurityLevelFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Error getting security level settings for zone {ZoneId}");

    private static readonly Action<ILogger, string?, string?, Exception?> _logUpdateSecurityLevel =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Updating security level settings for zone {ZoneId} to {Level}");

    private static readonly Action<ILogger, string?, Exception?> _logUpdateSecurityLevelFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Error updating security level settings for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logGetWaf =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Getting WAF settings for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logGetWafFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Error getting WAF settings for zone {ZoneId}");

    private static readonly Action<ILogger, string?, bool, Exception?> _logUpdateWaf =
        LoggerMessage.Define<string?, bool>(LogLevel.Information, default, "Updating WAF settings for zone {ZoneId} to {Enabled}");

    private static readonly Action<ILogger, string?, Exception?> _logUpdateWafFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Error updating WAF settings for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logEnableWaf =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Enabling WAF for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logEnableWafFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Error enabling WAF for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logDisableWaf =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Disabling WAF for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logDisableWafFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Error disabling WAF for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logGetBrowserIntegrityCheck =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Getting Browser Integrity Check settings for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logGetBrowserIntegrityCheckFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Error getting Browser Integrity Check settings for zone {ZoneId}");

    private static readonly Action<ILogger, string?, bool, Exception?> _logUpdateBrowserIntegrityCheck =
        LoggerMessage.Define<string?, bool>(LogLevel.Information, default, "Updating Browser Integrity Check settings for zone {ZoneId} to {Enabled}");

    private static readonly Action<ILogger, string?, Exception?> _logUpdateBrowserIntegrityCheckFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Error updating Browser Integrity Check settings for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logGetJavaScriptDetection =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Getting JavaScript Detection settings for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logGetJavaScriptDetectionFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Error getting JavaScript Detection settings for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logGetAlwaysUseHttps =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Getting Always Use HTTPS settings for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logGetAlwaysUseHttpsFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Error getting Always Use HTTPS settings for zone {ZoneId}");

    private static readonly Action<ILogger, string?, bool, Exception?> _logUpdateAlwaysUseHttps =
        LoggerMessage.Define<string?, bool>(LogLevel.Information, default, "Updating Always Use HTTPS settings for zone {ZoneId} to {Enabled}");

    private static readonly Action<ILogger, string?, Exception?> _logUpdateAlwaysUseHttpsFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Error updating Always Use HTTPS settings for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logEnableAlwaysUseHttps =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Enabling Always Use HTTPS for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logEnableAlwaysUseHttpsFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Error enabling Always Use HTTPS for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logDisableAlwaysUseHttps =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Disabling Always Use HTTPS for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logDisableAlwaysUseHttpsFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Error disabling Always Use HTTPS for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logGetAutomaticHttpsRewrites =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Getting Automatic HTTPS Rewrites settings for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logGetAutomaticHttpsRewritesFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Error getting Automatic HTTPS Rewrites settings for zone {ZoneId}");

    private static readonly Action<ILogger, string?, bool, Exception?> _logUpdateAutomaticHttpsRewrites =
        LoggerMessage.Define<string?, bool>(LogLevel.Information, default, "Updating Automatic HTTPS Rewrites settings for zone {ZoneId} to {Enabled}");

    private static readonly Action<ILogger, string?, Exception?> _logUpdateAutomaticHttpsRewritesFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Error updating Automatic HTTPS Rewrites settings for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logEnableAutomaticHttpsRewrites =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Enabling Automatic HTTPS Rewrites for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logEnableAutomaticHttpsRewritesFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Error enabling Automatic HTTPS Rewrites for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logDisableAutomaticHttpsRewrites =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Disabling Automatic HTTPS Rewrites for zone {ZoneId}");

    private static readonly Action<ILogger, string?, Exception?> _logDisableAutomaticHttpsRewritesFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Error disabling Automatic HTTPS Rewrites for zone {ZoneId}");

    private readonly ICloudflareClientUtil _client;
    private readonly ILogger<CloudflareSecurityUtil> _logger;

    public CloudflareSecurityUtil(ICloudflareClientUtil client, ILogger<CloudflareSecurityUtil> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async ValueTask<ZoneSettingsGetSingleSetting200Response?> GetSecurityLevel(string zoneId, CancellationToken cancellationToken = default)
    {
        _logGetSecurityLevel(_logger, zoneId, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            return await BuildSetting(adapter, zoneId, "security_level").GetAsync(cancellationToken: cancellationToken).NoSync();
        }
        catch (Exception ex)
        {
            _logGetSecurityLevelFailed(_logger, zoneId, ex);
            throw;
        }
    }

    public async ValueTask<ZoneSettingsEditSingleSetting200Response?> UpdateSecurityLevel(string zoneId, string level, CancellationToken cancellationToken = default)
    {
        _logUpdateSecurityLevel(_logger, zoneId, level, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            var requestBody = new ZonesZoneSettingsSingleRequest
            {
                ZonesZoneSettingsSingleRequestOneOf2 = new ZonesZoneSettingsSingleRequestOneOf2
                {
                    Value = new ZonesSettingValue
                    {
                        ZonesSecurityLevelValue = level.ToEnum<ZonesSecurityLevelValue>()
                    }
                }
            };
            return await BuildSetting(adapter, zoneId, "security_level").PatchAsync(requestBody, cancellationToken: cancellationToken).NoSync();
        }
        catch (Exception ex)
        {
            _logUpdateSecurityLevelFailed(_logger, zoneId, ex);
            throw;
        }
    }

    public async ValueTask<ZoneSettingsGetSingleSetting200Response?> GetWaf(string zoneId, CancellationToken cancellationToken = default)
    {
        _logGetWaf(_logger, zoneId, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            return await BuildSetting(adapter, zoneId, "waf").GetAsync(cancellationToken: cancellationToken).NoSync();
        }
        catch (Exception ex)
        {
            _logGetWafFailed(_logger, zoneId, ex);
            throw;
        }
    }

    public async ValueTask<ZoneSettingsEditSingleSetting200Response?> UpdateWaf(string zoneId, bool enabled, CancellationToken cancellationToken = default)
    {
        _logUpdateWaf(_logger, zoneId, enabled, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            var requestBody = new ZonesZoneSettingsSingleRequest
            {
                ZonesZoneSettingsSingleRequestOneOf2 = new ZonesZoneSettingsSingleRequestOneOf2
                {
                    Value = new ZonesSettingValue
                    {
                        ZonesWafValue = enabled ? ZonesWafValue.On : ZonesWafValue.Off
                    }
                }
            };
            return await BuildSetting(adapter, zoneId, "waf").PatchAsync(requestBody, cancellationToken: cancellationToken).NoSync();
        }
        catch (Exception ex)
        {
            _logUpdateWafFailed(_logger, zoneId, ex);
            throw;
        }
    }

    public async ValueTask<ZoneSettingsEditSingleSetting200Response?> EnableWaf(string zoneId, CancellationToken cancellationToken = default)
    {
        _logEnableWaf(_logger, zoneId, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            var requestBody = new ZonesZoneSettingsSingleRequest
            {
                ZonesZoneSettingsSingleRequestOneOf2 = new ZonesZoneSettingsSingleRequestOneOf2
                {
                    Value = new ZonesSettingValue
                    {
                        ZonesWafValue = ZonesWafValue.On
                    }
                }
            };
            return await BuildSetting(adapter, zoneId, "waf").PatchAsync(requestBody, cancellationToken: cancellationToken).NoSync();
        }
        catch (Exception ex)
        {
            _logEnableWafFailed(_logger, zoneId, ex);
            throw;
        }
    }

    public async ValueTask<ZoneSettingsEditSingleSetting200Response?> DisableWaf(string zoneId, CancellationToken cancellationToken = default)
    {
        _logDisableWaf(_logger, zoneId, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            var requestBody = new ZonesZoneSettingsSingleRequest
            {
                ZonesZoneSettingsSingleRequestOneOf2 = new ZonesZoneSettingsSingleRequestOneOf2
                {
                    Value = new ZonesSettingValue
                    {
                        ZonesWafValue = ZonesWafValue.Off
                    }
                }
            };
            return await BuildSetting(adapter, zoneId, "waf").PatchAsync(requestBody, cancellationToken: cancellationToken).NoSync();
        }
        catch (Exception ex)
        {
            _logDisableWafFailed(_logger, zoneId, ex);
            throw;
        }
    }

    public async ValueTask<ZoneSettingsGetSingleSetting200Response?> GetBrowserIntegrityCheck(string zoneId, CancellationToken cancellationToken = default)
    {
        _logGetBrowserIntegrityCheck(_logger, zoneId, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            return await BuildSetting(adapter, zoneId, "browser_check").GetAsync(cancellationToken: cancellationToken).NoSync();
        }
        catch (Exception ex)
        {
            _logGetBrowserIntegrityCheckFailed(_logger, zoneId, ex);
            throw;
        }
    }

    public async ValueTask<ZoneSettingsEditSingleSetting200Response?> UpdateBrowserIntegrityCheck(string zoneId, bool enabled, CancellationToken cancellationToken = default)
    {
        _logUpdateBrowserIntegrityCheck(_logger, zoneId, enabled, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            var requestBody = new ZonesZoneSettingsSingleRequest
            {
                ZonesZoneSettingsSingleRequestOneOf2 = new ZonesZoneSettingsSingleRequestOneOf2
                {
                    Value = new ZonesSettingValue
                    {
                        ZonesBrowserCheckValue = enabled ? ZonesBrowserCheckValue.On : ZonesBrowserCheckValue.Off
                    }
                }
            };
            return await BuildSetting(adapter, zoneId, "browser_check").PatchAsync(requestBody, cancellationToken: cancellationToken).NoSync();
        }
        catch (Exception ex)
        {
            _logUpdateBrowserIntegrityCheckFailed(_logger, zoneId, ex);
            throw;
        }
    }

    public async ValueTask<ZoneSettingsGetSingleSetting200Response?> GetJavaScriptDetection(string zoneId, CancellationToken cancellationToken = default)
    {
        _logGetJavaScriptDetection(_logger, zoneId, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            return await BuildSetting(adapter, zoneId, "js_challenge").GetAsync(cancellationToken: cancellationToken).NoSync();
        }
        catch (Exception ex)
        {
            _logGetJavaScriptDetectionFailed(_logger, zoneId, ex);
            throw;
        }
    }


    public async ValueTask<ZoneSettingsGetSingleSetting200Response?> GetAlwaysUseHttps(string zoneId, CancellationToken cancellationToken = default)
    {
        _logGetAlwaysUseHttps(_logger, zoneId, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            return await BuildSetting(adapter, zoneId, "always_use_https").GetAsync(cancellationToken: cancellationToken).NoSync();
        }
        catch (Exception ex)
        {
            _logGetAlwaysUseHttpsFailed(_logger, zoneId, ex);
            throw;
        }
    }

    public async ValueTask<ZoneSettingsEditSingleSetting200Response?> UpdateAlwaysUseHttps(string zoneId, bool enabled, CancellationToken cancellationToken = default)
    {
        _logUpdateAlwaysUseHttps(_logger, zoneId, enabled, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            var requestBody = new ZonesZoneSettingsSingleRequest
            {
                ZonesZoneSettingsSingleRequestOneOf2 = new ZonesZoneSettingsSingleRequestOneOf2
                {
                    Value = new ZonesSettingValue
                    {
                        ZonesAlwaysUseHttpsValue = enabled ? ZonesAlwaysUseHttpsValue.On : ZonesAlwaysUseHttpsValue.Off
                    }
                }
            };

            return await BuildSetting(adapter, zoneId, "always_use_https").PatchAsync(requestBody, cancellationToken: cancellationToken).NoSync();
        }
        catch (Exception ex)
        {
            _logUpdateAlwaysUseHttpsFailed(_logger, zoneId, ex);
            throw;
        }
    }

    public async ValueTask<ZoneSettingsEditSingleSetting200Response?> EnableAlwaysUseHttps(string zoneId, CancellationToken cancellationToken = default)
    {
        _logEnableAlwaysUseHttps(_logger, zoneId, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            var requestBody = new ZonesZoneSettingsSingleRequest
            {
                ZonesZoneSettingsSingleRequestOneOf2 = new ZonesZoneSettingsSingleRequestOneOf2
                {
                    Value = new ZonesSettingValue
                    {
                        ZonesAlwaysUseHttpsValue = ZonesAlwaysUseHttpsValue.On
                    }
                }
            };

            return await BuildSetting(adapter, zoneId, "always_use_https").PatchAsync(requestBody, cancellationToken: cancellationToken).NoSync();
        }
        catch (Exception ex)
        {
            _logEnableAlwaysUseHttpsFailed(_logger, zoneId, ex);
            throw;
        }
    }

    public async ValueTask<ZoneSettingsEditSingleSetting200Response?> DisableAlwaysUseHttps(string zoneId, CancellationToken cancellationToken = default)
    {
        _logDisableAlwaysUseHttps(_logger, zoneId, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            var requestBody = new ZonesZoneSettingsSingleRequest
            {
                ZonesZoneSettingsSingleRequestOneOf2 = new ZonesZoneSettingsSingleRequestOneOf2
                {
                    Value = new ZonesSettingValue
                    {
                        ZonesAlwaysUseHttpsValue = ZonesAlwaysUseHttpsValue.Off
                    }
                }
            };

            return await BuildSetting(adapter, zoneId, "always_use_https").PatchAsync(requestBody, cancellationToken: cancellationToken).NoSync();
        }
        catch (Exception ex)
        {
            _logDisableAlwaysUseHttpsFailed(_logger, zoneId, ex);
            throw;
        }
    }

    public async ValueTask<ZoneSettingsGetSingleSetting200Response?> GetAutomaticHttpsRewrites(string zoneId, CancellationToken cancellationToken = default)
    {
        _logGetAutomaticHttpsRewrites(_logger, zoneId, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            return await BuildSetting(adapter, zoneId, "automatic_https_rewrites").GetAsync(cancellationToken: cancellationToken).NoSync();
        }
        catch (Exception ex)
        {
            _logGetAutomaticHttpsRewritesFailed(_logger, zoneId, ex);
            throw;
        }
    }

    public async ValueTask<ZoneSettingsEditSingleSetting200Response?> UpdateAutomaticHttpsRewrites(string zoneId, bool enabled, CancellationToken cancellationToken = default)
    {
        _logUpdateAutomaticHttpsRewrites(_logger, zoneId, enabled, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            var requestBody = new ZonesZoneSettingsSingleRequest
            {
                ZonesZoneSettingsSingleRequestOneOf2 = new ZonesZoneSettingsSingleRequestOneOf2
                {
                    Value = new ZonesSettingValue
                    {
                        ZonesAutomaticHttpsRewritesValue = enabled ? ZonesAutomaticHttpsRewritesValue.On : ZonesAutomaticHttpsRewritesValue.Off
                    }
                }
            };

            return await BuildSetting(adapter, zoneId, "automatic_https_rewrites").PatchAsync(requestBody, cancellationToken: cancellationToken).NoSync();
        }
        catch (Exception ex)
        {
            _logUpdateAutomaticHttpsRewritesFailed(_logger, zoneId, ex);
            throw;
        }
    }

    public async ValueTask<ZoneSettingsEditSingleSetting200Response?> EnableAutomaticHttpsRewrites(string zoneId, CancellationToken cancellationToken = default)
    {
        _logEnableAutomaticHttpsRewrites(_logger, zoneId, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            var requestBody = new ZonesZoneSettingsSingleRequest
            {
                ZonesZoneSettingsSingleRequestOneOf2 = new ZonesZoneSettingsSingleRequestOneOf2
                {
                    Value = new ZonesSettingValue
                    {
                        ZonesAutomaticHttpsRewritesValue = ZonesAutomaticHttpsRewritesValue.On
                    }
                }
            };

            return await BuildSetting(adapter, zoneId, "automatic_https_rewrites").PatchAsync(requestBody, cancellationToken: cancellationToken).NoSync();
        }
        catch (Exception ex)
        {
            _logEnableAutomaticHttpsRewritesFailed(_logger, zoneId, ex);
            throw;
        }
    }

    public async ValueTask<ZoneSettingsEditSingleSetting200Response?> DisableAutomaticHttpsRewrites(string zoneId, CancellationToken cancellationToken = default)
    {
        _logDisableAutomaticHttpsRewrites(_logger, zoneId, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            var requestBody = new ZonesZoneSettingsSingleRequest
            {
                ZonesZoneSettingsSingleRequestOneOf2 = new ZonesZoneSettingsSingleRequestOneOf2
                {
                    Value = new ZonesSettingValue
                    {
                        ZonesAutomaticHttpsRewritesValue = ZonesAutomaticHttpsRewritesValue.Off
                    }
                }
            };

            return await BuildSetting(adapter, zoneId, "automatic_https_rewrites").PatchAsync(requestBody, cancellationToken: cancellationToken).NoSync();
        }
        catch (Exception ex)
        {
            _logDisableAutomaticHttpsRewritesFailed(_logger, zoneId, ex);
            throw;
        }
    }

    internal static WithSettingItemRequestBuilder BuildSetting(IRequestAdapter adapter, string zoneId, string settingId)
    {
        string baseUrl = adapter.BaseUrl ?? throw new InvalidOperationException("The Cloudflare request adapter has no base URL.");
        return new WithSettingItemRequestBuilder(new Dictionary<string, object> { ["baseurl"] = baseUrl, ["zoneId"] = zoneId, ["settingId"] = settingId }, adapter);
    }
}
