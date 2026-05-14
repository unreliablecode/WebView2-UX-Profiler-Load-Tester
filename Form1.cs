using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json.Linq;
using OfficeOpenXml;
using OfficeOpenXml.Drawing.Chart;
using OfficeOpenXml.Style;
using OfficeOpenXml.Table;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Bench
{
    public class ClientMetric
    {
        public int ClientId { get; set; }
        public bool IsSuccess { get; set; }
        public string ErrorMessage { get; set; }
        public double LoadTimeMs { get; set; }
        public double LatencyMs { get; set; }
        public double DclTimeMs { get; set; }
        public double FcpTimeMs { get; set; }
        public string FcpSource { get; set; } // Transparency flag for Enterprise Reporting
        public double ThroughputKbps { get; set; }
        public double TotalDataKb { get; set; }
        public string CurrentUrl { get; set; }
        public string UserDataFolder { get; set; }
    }

    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
            ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
        }

        private async void btnStart_Click(object sender, EventArgs e)
        {
            string targetUrl = txtUrl.Text.Trim();
            int totalClients = (int)numTotalClients.Value;
            int maxConcurrent = (int)numConcurrent.Value;
            bool isDashboardMode = chkDashboardMode.Checked;

            if (!Uri.IsWellFormedUriString(targetUrl, UriKind.Absolute))
            {
                MessageBox.Show("Please enter a valid absolute URL (e.g., http://localhost:8800).", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            btnStart.Enabled = false;
            chkDashboardMode.Enabled = false;
            Text = $"Running Load Test: 0/{totalClients} completed...";

            // Clear previous panels completely
            foreach (Control c in flowLayoutPanel1.Controls)
            {
                if (c is Panel p)
                {
                    foreach (Control inner in p.Controls)
                        if (inner is WebView2 wv) wv.Dispose();
                }
            }
            flowLayoutPanel1.Controls.Clear();

            var metrics = new List<ClientMetric>();
            var throttler = new SemaphoreSlim(maxConcurrent);
            var tasks = new List<Task>();

            try
            {
                string version = CoreWebView2Environment.GetAvailableBrowserVersionString();
            }
            catch (Exception)
            {
                MessageBox.Show("Microsoft Edge WebView2 Runtime is not installed.", "Fatal Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                btnStart.Enabled = true;
                return;
            }

            for (int i = 0; i < totalClients; i++)
            {
                int clientId = i + 1;
                tasks.Add(ExecuteIsolatedSessionAsync(targetUrl, clientId, throttler, metrics, totalClients, isDashboardMode));
            }

            await Task.WhenAll(tasks);

            Text = "Compiling Excel Report...";

            try
            {
                string reportPath = GenerateEnterpriseReport(metrics, targetUrl, maxConcurrent);
                Text = "Test Complete! Report Generated.";
                Process.Start("explorer.exe", $"/select,\"{reportPath}\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to save Excel file: {ex.Message}", "Save Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            btnStart.Enabled = true;
            chkDashboardMode.Enabled = true;
        }

        private async Task ExecuteIsolatedSessionAsync(string url, int clientId, SemaphoreSlim throttler, List<ClientMetric> metricsList, int totalClients, bool showDashboard)
        {
            await throttler.WaitAsync();

            var metric = new ClientMetric { ClientId = clientId };
            WebView2 webView = null;
            Panel container = null;
            Label overlayLabel = null;

            try
            {
                container = new Panel { Width = 500, Height = 400, Margin = new Padding(8), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.FromArgb(20, 20, 20) };
                overlayLabel = new Label
                {
                    Dock = DockStyle.Top,
                    Height = 45,
                    BackColor = Color.Black,
                    ForeColor = Color.Cyan,
                    Font = new Font("Consolas", 8.5F, FontStyle.Bold),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Text = $" Client [{clientId}] - Initializing..."
                };

                webView = new WebView2 { Dock = DockStyle.Fill, Visible = showDashboard };

                container.Controls.Add(overlayLabel);
                container.Controls.Add(webView);

                if (showDashboard) flowLayoutPanel1.Controls.Add(container);
                else Controls.Add(webView);

                string isolatedFolder = Path.Combine(Path.GetTempPath(), "LoadTest", Guid.NewGuid().ToString());
                metric.UserDataFolder = isolatedFolder;

                // Disable rendering sleep states so background tasks try to capture true FCP
                var options = new CoreWebView2EnvironmentOptions(
                    "--disable-extensions --disable-background-networking --disable-sync --mute-audio --disable-default-apps --no-first-run --disable-background-timer-throttling --disable-backgrounding-occluded-windows --disable-renderer-backgrounding"
                );

                var env = await CoreWebView2Environment.CreateAsync(null, isolatedFolder, options);
                await webView.EnsureCoreWebView2Async(env);

                bool isNavigating = true;
                bool hasError = false;
                string errorMsg = "";

                webView.CoreWebView2.NavigationStarting += (s, e) => { isNavigating = true; overlayLabel.Text = $" Client [{clientId}] - Navigating..."; };
                webView.CoreWebView2.NavigationCompleted += (s, e) =>
                {
                    isNavigating = false;
                    if (!e.IsSuccess) { hasError = true; errorMsg = e.WebErrorStatus.ToString(); }
                };

                webView.CoreWebView2.Navigate(url);

                int timeoutWait = 0;
                while (timeoutWait < 300)
                {
                    await Task.Delay(100);
                    timeoutWait++;

                    if (hasError) break;

                    if (!isNavigating)
                    {
                        overlayLabel.Text = $" Client [{clientId}] - Network Settling...";
                        await Task.Delay(1500); // Network Idle buffer for SPA redirects
                        timeoutWait += 15;
                        if (!isNavigating) break;
                    }
                }

                if (hasError)
                {
                    metric.IsSuccess = false;
                    metric.ErrorMessage = $"Network Error: {errorMsg}";
                    overlayLabel.Text = $" Client [{clientId}] - Failed: {errorMsg}";
                    overlayLabel.ForeColor = Color.Red;
                }
                else if (timeoutWait >= 300)
                {
                    metric.IsSuccess = false;
                    metric.ErrorMessage = "Timeout (30s exceeded)";
                    overlayLabel.Text = $" Client [{clientId}] - Timeout Exceeded";
                    overlayLabel.ForeColor = Color.Red;
                    webView.CoreWebView2.Stop();
                }
                else
                {
                    metric.IsSuccess = true;
                    metric.CurrentUrl = webView.Source.ToString();

                    string js = @"
                    (() => {
                        let nav = performance.getEntriesByType('navigation')[0];
                        let paint = performance.getEntriesByName('first-contentful-paint')[0];
                        
                        // Accurately sum ALL resources payload
                        let resources = performance.getEntriesByType('resource');
                        let totalBytes = (nav ? nav.transferSize : 0);
                        resources.forEach(res => { totalBytes += (res.transferSize || 0); });

                        let fcpTime = paint ? paint.startTime : 0;
                        let fcpSource = paint ? 'True GPU Paint' : 'Pending';

                        // Smart Fallback with Transparency Flag
                        if (fcpTime === 0 && nav) {
                            fcpTime = nav.domContentLoadedEventEnd;
                            fcpSource = 'Estimated (DCL)';
                        }

                        return JSON.stringify({
                            loadTime: nav ? nav.duration : 0,
                            latency: nav ? (nav.responseStart - nav.requestStart) : 0,
                            dcl: nav ? nav.domContentLoadedEventEnd : 0,
                            fcp: fcpTime,
                            fcpSource: fcpSource,
                            transferSize: totalBytes
                        });
                    })();";

                    try
                    {
                        string jsonResult = await webView.ExecuteScriptAsync(js);
                        var data = JObject.Parse(JToken.Parse(jsonResult).ToString());

                        metric.LoadTimeMs = Math.Round(data["loadTime"]?.Value<double>() ?? 0, 2);
                        metric.LatencyMs = Math.Round(data["latency"]?.Value<double>() ?? 0, 2);
                        metric.DclTimeMs = Math.Round(data["dcl"]?.Value<double>() ?? 0, 2);
                        metric.FcpTimeMs = Math.Round(data["fcp"]?.Value<double>() ?? 0, 2);
                        metric.FcpSource = data["fcpSource"]?.ToString() ?? "Unknown";

                        double bytes = data["transferSize"]?.Value<double>() ?? 0;
                        metric.TotalDataKb = Math.Round(bytes / 1024.0, 2);

                        if (metric.LoadTimeMs > 0)
                            metric.ThroughputKbps = Math.Round(metric.TotalDataKb / (metric.LoadTimeMs / 1000.0), 2);

                        overlayLabel.ForeColor = Color.Lime;
                        overlayLabel.Text = $" [{clientId}] Lat: {metric.LatencyMs}ms | Load: {metric.LoadTimeMs}ms\n {metric.ThroughputKbps} KB/s | Data: {metric.TotalDataKb} KB | {new Uri(metric.CurrentUrl).PathAndQuery}";
                    }
                    catch (Exception parseEx)
                    {
                        metric.ErrorMessage = $"Telemetry Parse Error: {parseEx.Message}";
                        overlayLabel.ForeColor = Color.Orange;
                    }
                }
            }
            catch (Exception ex)
            {
                metric.IsSuccess = false;
                metric.ErrorMessage = $"Setup Error: {ex.Message}";
                if (overlayLabel != null) overlayLabel.Text = "Crash Error";
            }
            finally
            {
                // The Freeze Technique
                if (webView != null)
                {
                    if (showDashboard && container != null)
                    {
                        container.Controls.Remove(webView);
                        Label frozenLabel = new Label { Text = "BENCHMARK CAPTURED\n(Engine Disabled to Save CPU)", ForeColor = Color.DimGray, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
                        container.Controls.Add(frozenLabel);
                    }
                    else if (!showDashboard)
                    {
                        Controls.Remove(webView);
                    }

                    webView.Dispose();
                }

                try { if (Directory.Exists(metric.UserDataFolder)) Directory.Delete(metric.UserDataFolder, true); } catch { }

                metricsList.Add(metric);
                Text = $"Running Load Test: {metricsList.Count}/{totalClients} completed...";
                throttler.Release();
            }
        }

        private string GenerateEnterpriseReport(List<ClientMetric> metrics, string url, int concurrency)
        {
            string appDirectory = AppDomain.CurrentDomain.BaseDirectory;
            string fileName = $"Load_Report_{new Uri(url).Host.Replace(".", "_")}_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
            string filePath = Path.Combine(appDirectory, fileName);

            using (var package = new ExcelPackage(new FileInfo(filePath)))
            {
                package.Workbook.Properties.Title = "Web Performance Benchmark";
                package.Workbook.Properties.Company = "Internal QA";

                var successMetrics = metrics.Where(m => m.IsSuccess).OrderBy(m => m.ClientId).ToList();

                // === SHEET 1: EXECUTIVE SUMMARY ===
                var summary = package.Workbook.Worksheets.Add("Executive Summary");
                summary.Cells["A1"].Value = "CONFIDENTIAL: HIGH GRADE DATA";
                summary.Cells["A1:D1"].Merge = true;
                summary.Cells["A1"].Style.Font.Color.SetColor(System.Drawing.Color.Red);
                summary.Cells["A1"].Style.Font.Bold = true;

                summary.Cells["A3"].Value = "Target Application:";
                summary.Cells["B3"].Value = url;
                summary.Cells["A4"].Value = "Total Clients Run:";
                summary.Cells["B4"].Value = metrics.Count;
                summary.Cells["A5"].Value = "Concurrency Limit:";
                summary.Cells["B5"].Value = concurrency;
                summary.Cells["A6"].Value = "Success Rate:";
                summary.Cells["B6"].Value = $"{((double)successMetrics.Count / metrics.Count):P2}";

                if (successMetrics.Any())
                {
                    summary.Cells["A8"].Value = "Key Performance Indicators (Averages)";
                    summary.Cells["A8:B8"].Merge = true;
                    summary.Cells["A8"].Style.Font.Bold = true;
                    summary.Cells["A8"].Style.Fill.PatternType = ExcelFillStyle.Solid;
                    summary.Cells["A8"].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);

                    summary.Cells["A9"].Value = "Average Load Time:";
                    summary.Cells["B9"].Value = $"{successMetrics.Average(m => m.LoadTimeMs):F0} ms";
                    summary.Cells["A10"].Value = "Average Latency (TTFB):";
                    summary.Cells["B10"].Value = $"{successMetrics.Average(m => m.LatencyMs):F0} ms";
                    summary.Cells["A11"].Value = "Average FCP:";
                    summary.Cells["B11"].Value = $"{successMetrics.Average(m => m.FcpTimeMs):F0} ms";
                    summary.Cells["A12"].Value = "Avg Throughput:";
                    summary.Cells["B12"].Value = $"{successMetrics.Average(m => m.ThroughputKbps):F0} KB/s";
                    summary.Cells["A13"].Value = "Avg Data per Client:";
                    summary.Cells["B13"].Value = $"{successMetrics.Average(m => m.TotalDataKb):F0} KB";
                    summary.Cells["A14"].Value = "Total Data Transferred:";
                    summary.Cells["B14"].Value = $"{successMetrics.Sum(m => m.TotalDataKb):F0} KB";
                }
                summary.Cells.AutoFitColumns();

                // === SHEET 2: STATISTICAL PLOTS ===
                if (successMetrics.Any())
                {
                    var stats = package.Workbook.Worksheets.Add("Statistical Plots");

                    stats.Cells["A1"].Value = "Client ID";
                    stats.Cells["B1"].Value = "Load Time (ms)";
                    stats.Cells["C1"].Value = "Latency TTFB (ms)";
                    stats.Cells["D1"].Value = "Throughput (KB/s)";
                    stats.Cells["A1:D1"].Style.Font.Bold = true;

                    for (int i = 0; i < successMetrics.Count; i++)
                    {
                        stats.Cells[i + 2, 1].Value = successMetrics[i].ClientId;
                        stats.Cells[i + 2, 2].Value = successMetrics[i].LoadTimeMs;
                        stats.Cells[i + 2, 3].Value = successMetrics[i].LatencyMs;
                        stats.Cells[i + 2, 4].Value = successMetrics[i].ThroughputKbps;
                    }

                    int total = successMetrics.Count;

                    var chartLoad = stats.Drawings.AddChart("LoadTimeChart", eChartType.LineMarkers);
                    chartLoad.Title.Text = "Load Time Trajectory";
                    chartLoad.SetPosition(1, 0, 7, 0);
                    chartLoad.SetSize(600, 250);
                    var loadSeries = chartLoad.Series.Add(stats.Cells[2, 2, total + 1, 2], stats.Cells[2, 1, total + 1, 1]);
                    loadSeries.Header = "Load Time (ms)";

                    var chartLatency = stats.Drawings.AddChart("LatencyChart", eChartType.LineMarkers);
                    chartLatency.Title.Text = "Latency (TTFB) Trajectory";
                    chartLatency.SetPosition(15, 0, 7, 0);
                    chartLatency.SetSize(600, 250);
                    var latSeries = chartLatency.Series.Add(stats.Cells[2, 3, total + 1, 3], stats.Cells[2, 1, total + 1, 1]);
                    latSeries.Header = "Latency (ms)";

                    var chartTp = stats.Drawings.AddChart("ThroughputChart", eChartType.ColumnClustered);
                    chartTp.Title.Text = "Bandwidth Throughput per Client";
                    chartTp.SetPosition(29, 0, 7, 0);
                    chartTp.SetSize(600, 250);
                    var tpSeries = chartTp.Series.Add(stats.Cells[2, 4, total + 1, 4], stats.Cells[2, 1, total + 1, 1]);
                    tpSeries.Header = "Throughput (KB/s)";

                    stats.Cells.AutoFitColumns();
                }

                // === SHEET 3: RAW TELEMETRY DATA ===
                var dataSheet = package.Workbook.Worksheets.Add("Raw Telemetry");
                dataSheet.Cells[1, 1].Value = "Client ID";
                dataSheet.Cells[1, 2].Value = "Final URL";
                dataSheet.Cells[1, 3].Value = "Status";
                dataSheet.Cells[1, 4].Value = "Error Note";
                dataSheet.Cells[1, 5].Value = "Load Time (ms)";
                dataSheet.Cells[1, 6].Value = "Latency TTFB (ms)";
                dataSheet.Cells[1, 7].Value = "DCL Time (ms)";
                dataSheet.Cells[1, 8].Value = "FCP Time (ms)";
                dataSheet.Cells[1, 9].Value = "FCP Source"; // TRANSPARENCY COLUMN
                dataSheet.Cells[1, 10].Value = "Throughput (KB/s)";
                dataSheet.Cells[1, 11].Value = "Total Data (KB)";

                for (int i = 0; i < metrics.Count; i++)
                {
                    var m = metrics[i];
                    dataSheet.Cells[i + 2, 1].Value = m.ClientId;
                    dataSheet.Cells[i + 2, 2].Value = m.CurrentUrl ?? "-";
                    dataSheet.Cells[i + 2, 3].Value = m.IsSuccess ? "Success" : "Failed";
                    dataSheet.Cells[i + 2, 4].Value = m.ErrorMessage ?? "-";
                    dataSheet.Cells[i + 2, 5].Value = m.LoadTimeMs;
                    dataSheet.Cells[i + 2, 6].Value = m.LatencyMs;
                    dataSheet.Cells[i + 2, 7].Value = m.DclTimeMs;
                    dataSheet.Cells[i + 2, 8].Value = m.FcpTimeMs;
                    dataSheet.Cells[i + 2, 9].Value = m.FcpSource ?? "-";
                    dataSheet.Cells[i + 2, 10].Value = m.ThroughputKbps;
                    dataSheet.Cells[i + 2, 11].Value = m.TotalDataKb;
                }

                var tableRange = dataSheet.Cells[1, 1, metrics.Count + 1, 11];
                var table = dataSheet.Tables.Add(tableRange, "TelemetryTable");
                table.TableStyle = TableStyles.Medium2;

                dataSheet.ConditionalFormatting.AddDatabar(dataSheet.Cells[2, 5, metrics.Count + 1, 5], System.Drawing.Color.LightCoral);
                dataSheet.Cells.AutoFitColumns();

                package.Save();
            }
            return filePath;
        }
    }
}
