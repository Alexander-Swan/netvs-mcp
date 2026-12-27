// FX-WEB on http://127.0.0.1:5185. Elements: #counter, #increment, #name, #status, link to /page2.
// On load the page logs "qa-web-ready" to the console and fetches /api/ping (a known network request).
// Every server request is counted; GET /api/stats returns the counts (independent oracle for web_network).
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var stats = new System.Collections.Concurrent.ConcurrentDictionary<string, int>();
app.Use(async (context, next) => { stats.AddOrUpdate(context.Request.Path, 1, (_, n) => n + 1); await next(); });

app.MapGet("/", () => Results.Content("""
<!doctype html>
<html lang="en">
<head><meta charset="utf-8"><title>QA Web Fixture</title></head>
<body>
  <h1 id="title">QA Web Fixture</h1>
  <p>Count: <span id="counter">0</span></p>
  <button id="increment" type="button">Increment</button>
  <input id="name" name="name" autocomplete="off">
  <p id="status" role="status">loading</p>
  <a id="page2" href="/page2">Page 2</a>
  <script>
    const counter = document.getElementById('counter');
    document.getElementById('increment').addEventListener('click', () => {
      counter.textContent = String(Number(counter.textContent) + 1);
      console.log('qa-increment ' + counter.textContent);
    });
    document.getElementById('name').addEventListener('input', e => console.log('qa-name ' + e.target.value));
    fetch('/api/ping').then(r => r.json()).then(j => {
      document.getElementById('status').textContent = j.status;
      console.log('qa-web-ready');
    });
  </script>
</body>
</html>
""", "text/html"));
app.MapGet("/page2", () => Results.Content("<!doctype html><html><head><title>QA Page 2</title></head><body><h1 id=\"title2\">Page 2</h1></body></html>", "text/html"));
app.MapGet("/api/ping", () => Results.Json(new { status = "ready" }));
app.MapGet("/api/stats", () => Results.Json(stats));
app.Run();
