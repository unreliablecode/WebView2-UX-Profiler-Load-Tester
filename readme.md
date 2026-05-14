# WebView2 UX Profiler & Load Tester

A C# Windows Forms application that utilizes isolated Chromium (Edge WebView2) engines to benchmark real-world web application performance. 

Unlike traditional protocol-level load testers that only measure server response times, this tool renders the actual DOM, executes JavaScript, and measures the exact milliseconds it takes for a user's screen to paint. It is specifically designed to handle modern Single Page Applications (SPAs) like React, Vue, and Angular.

## ✨ Key Features

* **Real Browser Rendering:** Spawns multiple headless or visible Chromium instances. It doesn't just ping a server; it builds the website.
* **Deep W3C Telemetry:** Injects JavaScript to capture hyper-accurate W3C Navigation Timing metrics:
  * **Latency (TTFB):** Time to First Byte.
  * **Load Time:** Full document load duration.
  * **DCL (DOM Content Loaded):** When the HTML and core JS finish executing.
  * **FCP (First Contentful Paint):** When the GPU physically paints the first pixel on the screen.
  * **Throughput & Total Data:** Sums the true payload size (HTML, CSS, JS, Images).
* **SPA Network Idle Strategy:** Automatically waits for JavaScript routing and `<meta>` redirects to settle before capturing final telemetry.
* **CPU "Freeze" Optimization:** Immediately destroys the Chromium rendering engine the millisecond a test finishes, dropping CPU usage to 0% while retaining the visual dashboard overlay.
* **Smart GPU Fallback:** Intelligently falls back to DCL if the Windows OS suspends background GPU painting, ensuring your statistical averages aren't ruined by `0ms` paint errors.
* **Automated Excel Reporting:** Automatically generates a comprehensive `.xlsx` report featuring Executive Summaries, Percentile Distributions (p50, p90, p95), Trajectory Charts, and Raw Data tables.

## 🚀 Prerequisites

* Windows OS
* .NET 6.0 (or newer)
* [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/) (Usually pre-installed on Windows 10/11)
* **NuGet Packages Required:**
  * `Microsoft.Web.WebView2`
  * `EPPlus` (For Excel generation)
  * `Newtonsoft.Json` (For telemetry parsing)

## 💻 Usage

1. Clone the repository and open the solution in Visual Studio.
2. Build and run the project.
3. Enter the **Target URL** (e.g., `https://your-react-app.com/login`).
4. Set **Total Clients** (How many total sessions to simulate).
5. Set **Max Concurrent** (How many browsers to run at the exact same time). *Note: Keep this aligned with your CPU thread count (e.g., 10-12) for the most accurate client-side timing.*
6. Toggle **Dashboard Mode** if you want to watch the browsers render in a grid, or uncheck it for invisible background processing.
7. Click **Start Benchmark**. 
8. When finished, Windows Explorer will automatically open to highlight your generated Excel report.

## 📊 Understanding the Excel Report

The tool automatically generates an Excel file right next to the application executable. It contains three sheets:
1. **Executive Summary:** High-level averages, success rates, and concurrency limits.
2. **Statistical Plots:** Degradation curves, Latency over time, and Throughput clustered columns. Features exact percentiles (Min, p50/Median, p90, p95, Max) to help identify rare performance bottlenecks.
3. **Raw Telemetry:** Every single client's result. This includes a **Transparency Column** that explicitly states if an FCP metric was a "True GPU Paint" or "Estimated (DCL)" due to OS background throttling.

---

## 🏢 Is this suitable for Enterprise environments?

**Yes, but it depends on your specific testing goal.** In professional and enterprise environments, load testing is split into two distinct categories. It is critical to understand where this tool fits:

### 🟢 USE THIS FOR: Frontend UX Profiling & Client-Side Degradation
If your goal is to answer: *"What does it actually feel like for 20 users to log into our heavy React Dashboard simultaneously?"* — this tool is enterprise-ready. 

Because it runs actual Chromium engines, it accurately measures the exact moment the UI becomes usable. It proves client-side degradation (how slow the JavaScript executes when the host machine is stressed) and captures true FCP. It also features absolute data transparency in its reporting, ensuring stakeholders know exactly how metrics were captured.

### 🔴 DO NOT USE THIS FOR: Backend DDoS Simulation & High-Volume Stress Testing
If your goal is to answer: *"Can our AWS load balancers handle 10,000 requests per second during Black Friday?"* — this is the wrong tool. 

Actual browser engines require massive amounts of CPU, RAM, and GDI handles. Attempting to spawn 5,000 concurrent WebView2 instances will crash your testing machine long before your server feels any stress. For raw server stress testing, use protocol-level testers (like JMeter, K6, or Gatling) which fire raw HTTP requests without rendering the DOM. 

**The Verdict:** Use JMeter to see if your server survives. Use this **WebView2 UX Profiler** to see what your users actually experience when it does.

## 📄 License

This project is licensed under the MIT License - see the LICENSE file for details. *(Note: EPPlus requires a Non-Commercial license for free use, which is pre-configured in the source code. If using for commercial enterprise purposes, ensure you comply with Polyform Noncommercial licensing for EPPlus or swap to an alternative Excel library).*