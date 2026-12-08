using System;
using System.Collections.Generic;
using NUnit.Framework;

public class ComboSDKConfigTests
{
    [TestCase("topon")]
    [TestCase("honor_ads")]
    [TestCase("oppo_ads")]
    [TestCase("xiaomi_ads")]
    [TestCase("vivo_ads")]
    [TestCase("huawei_ads")]
    [TestCase("4399_ads")]
    [TestCase("uc_ads")]
    public void SupportAds_IsTrue_WhenAdsDomainPresent(string domain)
    {
        var config = new ComboSDKConfig(new List<string> { "weixin", domain });
        Assert.IsTrue(config.supportAds);
    }

    [Test]
    public void SupportAds_IsFalse_WhenNoAdsDomain()
    {
        var config = new ComboSDKConfig(new List<string> { "weixin", "uc" });
        Assert.IsFalse(config.supportAds);
    }

    [Test]
    public void SupportShare_IsTrue_WhenShareDomainPresent()
    {
        var config = new ComboSDKConfig(new List<string> { "uc_ads", "qq" });
        Assert.IsTrue(config.supportShare);
    }

    [Test]
    public void SupportShare_IsFalse_WhenOnlyAdsDomain()
    {
        var config = new ComboSDKConfig(new List<string> { "uc_ads" });
        Assert.IsFalse(config.supportShare);
    }

    [Test]
    public void Constructor_Throws_WhenDomainsEmpty()
    {
        Assert.Throws<ArgumentException>(() => new ComboSDKConfig(new List<string>()));
        Assert.Throws<ArgumentException>(() => new ComboSDKConfig(null));
    }
}
