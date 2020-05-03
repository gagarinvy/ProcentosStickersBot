using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Remote;

namespace ProcentosStickersBot.Service
{
    public class BrowserDriverController : IDisposable
    {
        private readonly ChromeDriver _driver;

        public BrowserDriverController(string path, IReadOnlyCollection<string> argumentOptions)
        {
            var options = new ChromeOptions();

            if (argumentOptions != null && argumentOptions.Any())
            {
                foreach (var option in argumentOptions)
                {
                    options.AddArgument(option);
                }
            }

            var location = Path.Combine(Directory.GetCurrentDirectory(), path);
            options.AddUserProfilePreference("profile.default_content_setting_values.popups", 1);
            options.AddUserProfilePreference("profile.default_content_setting_values.clipboard", 1);
            options.AddUserProfilePreference("profile.default_content_setting_values.notifications", 2);
            options.AddAdditionalCapability(CapabilityType.EnableProfiling, true, true);
            options.SetLoggingPreference(LogType.Browser, LogLevel.All);
            options.SetLoggingPreference(LogType.Driver, LogLevel.All);
            options.SetLoggingPreference("performance", LogLevel.All);
            options.ToCapabilities();

            _driver = new ChromeDriver(location, options, TimeSpan.FromSeconds(180));
        }

        public void Dispose()
        {
            _driver.Quit();
            _driver.Dispose();
        }

        public void Navigate(string url)
        {
            Uri.TryCreate(url, UriKind.Absolute, out var uri);
            _driver.Navigate().GoToUrl(uri);
        }

        public void TakeScreenShotAndSave(string path, ScreenshotImageFormat screenshotImageFormat)
        {
            _driver.GetScreenshot().SaveAsFile(path, screenshotImageFormat);
        }
    }
}
