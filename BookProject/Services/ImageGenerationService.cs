using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace BookProject.Services
{
    // Result of an image generation: a resolvable relative URL, the seed used
    // (so the look can be reproduced), and the full prompt.
    public class GenerationResult
    {
        public string ImageUrl { get; set; } = null!;   // e.g. "/generated/{guid}.png"
        public long? Seed { get; set; }
        public string Prompt { get; set; } = null!;
    }

    // Portraits and scenes are generated through ComfyUI but with SEPARATE
    // profiles (checkpoint + sampler settings), configured under ComfyUI:Portrait
    // and ComfyUI:Scene in appsettings. Portraits keep the fast DreamShaper XL
    // Lightning look; scenes use a higher-quality full model (e.g. Juggernaut XL)
    // at proper step counts. When a scene includes a character, that character's
    // saved appearance text is woven into the prompt ("descriptive consistency").
    public class ImageGenerationService
    {
        private readonly HttpClient _httpClient;

        private readonly string _comfyBaseUrl;   // e.g. "http://127.0.0.1:8188"
        private readonly string _clientId = Guid.NewGuid().ToString("N");

        // Independent generation profiles.
        private readonly ComfyProfile _portrait;
        private readonly ComfyProfile _scene;

        // Max time to wait for one image to finish rendering (first run also has
        // to load the checkpoint into VRAM, which can take a while).
        private static readonly TimeSpan ComfyRenderTimeout = TimeSpan.FromSeconds(300);
        private static readonly TimeSpan ComfyPollInterval = TimeSpan.FromMilliseconds(750);

        // Shared negative prompt for every generation.
        private const string ComfyNegativePrompt =
            "not safe for work, naked, nsfw, lowres, bad anatomy, worst quality, low quality, " +
            "deformed, extra limbs, disfigured, text, watermark, bad hands, extra fingers, " +
            "missing fingers, cropped, long neck, blurry";

        public ImageGenerationService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _comfyBaseUrl = (configuration["ComfyUI:BaseUrl"] ?? "http://127.0.0.1:8188").TrimEnd('/');

            // Portrait profile — defaults to the current DreamShaper XL Lightning
            // settings (also honours the legacy ComfyUI:Checkpoint key).
            _portrait = ReadProfile(
                configuration, "Portrait",
                defCheckpoint: configuration["ComfyUI:Checkpoint"] ?? "dreamshaperXL_lightningDPMSDE.safetensors",
                defSteps: 6, defCfg: 2.0, defSampler: "euler", defScheduler: "karras");

            // Scene profile — defaults tuned for a full (non-Lightning) SDXL model
            // such as Juggernaut XL. Set ComfyUI:Scene:Checkpoint to the exact
            // filename you downloaded into ComfyUI/models/checkpoints.
            _scene = ReadProfile(
                configuration, "Scene",
                defCheckpoint: "juggernautXL_v9Rundiffusionphoto2.safetensors",
                defSteps: 30, defCfg: 6.0, defSampler: "dpmpp_2m", defScheduler: "karras");
        }

        // --- Public API: portraits -------------------------------------------

        // A character portrait: fixed 832x1216 front-facing framing, using the
        // portrait profile (DreamShaper XL Lightning by default).
        public async Task<GenerationResult> GeneratePortraitAsync(
            string characterName, string? bookTitle, string appearanceDescription, string outputFolder)
        {
            var prompt = BuildPortraitPrompt(characterName, bookTitle, appearanceDescription);
            return await RenderAsync(prompt, width: 832, height: 1216, "BookProject_portrait", _portrait, outputFolder);
        }

        private static string BuildPortraitPrompt(string characterName, string? bookTitle, string appearanceDescription)
        {
            var subject = string.IsNullOrWhiteSpace(bookTitle)
                ? characterName.Trim()
                : $"{characterName.Trim()} from {bookTitle.Trim()}";

            var appearance = (appearanceDescription ?? string.Empty).Trim().TrimEnd(',', '.', ' ');
            var appearancePart = string.IsNullOrWhiteSpace(appearance) ? string.Empty : $"{appearance}, ";

            return
                $"{subject}, {appearancePart}front-facing portrait of a character, head and shoulders, " +
                "centered, looking at viewer, detailed face, character concept art, highly detailed, " +
                "masterpiece, best quality, sharp focus";
        }

        // --- Public API: scenes ----------------------------------------------

        // A scene: wide cinematic canvas, using the scene profile (Juggernaut XL
        // by default). Character appearance text is appended so the character
        // carries into the scene rather than appearing as a standalone portrait.
        public async Task<GenerationResult> GenerateSceneAsync(
            string sceneDescription, IEnumerable<string> characterAppearances, string outputFolder)
        {
            var prompt = BuildScenePrompt(sceneDescription, characterAppearances);
            return await RenderAsync(prompt, width: 1216, height: 832, "BookProject_scene", _scene, outputFolder);
        }

        private static string BuildScenePrompt(string sceneDescription, IEnumerable<string> characterAppearances)
        {
            var appearances = (characterAppearances ?? Enumerable.Empty<string>())
                .Where(a => !string.IsNullOrWhiteSpace(a))
                .Select(a => a.Trim().TrimEnd(',', '.', ' '))
                .ToList();

            var scene = (sceneDescription ?? string.Empty).Trim();
            var sb = new StringBuilder(scene);

            if (appearances.Count > 0)
            {
                sb.Append(". Featuring ");
                sb.Append(string.Join("; ", appearances));
                sb.Append(" — shown full body within the scene, interacting naturally");
            }

            sb.Append(", wide cinematic scene illustration, detailed environment, ")
              .Append("detailed background, characters in full body, cinematic lighting, ")
              .Append("highly detailed, masterpiece, best quality, sharp focus");

            return sb.ToString();
        }

        // --- ComfyUI core ----------------------------------------------------

        private async Task<GenerationResult> RenderAsync(
            string prompt, int width, int height, string filenamePrefix, ComfyProfile profile, string outputFolder)
        {
            var seed = Random.Shared.NextInt64(1, 9_007_199_254_740_991L);

            var imageBytes = await RunComfyAsync(prompt, ComfyNegativePrompt, width, height, seed, filenamePrefix, profile);

            var fileName = $"{Guid.NewGuid()}.png";
            Directory.CreateDirectory(outputFolder);
            await File.WriteAllBytesAsync(Path.Combine(outputFolder, fileName), imageBytes);

            return new GenerationResult
            {
                ImageUrl = $"/generated/{fileName}",
                Seed = seed,
                Prompt = prompt
            };
        }

        private async Task<byte[]> RunComfyAsync(
            string positivePrompt, string negativePrompt, int width, int height, long seed,
            string filenamePrefix, ComfyProfile profile)
        {
            var workflow = BuildComfyWorkflow(positivePrompt, negativePrompt, width, height, seed, filenamePrefix, profile);

            var payload = JsonSerializer.Serialize(new { prompt = workflow, client_id = _clientId });
            var content = new StringContent(payload, Encoding.UTF8, "application/json");

            HttpResponseMessage queueResponse;
            try
            {
                queueResponse = await _httpClient.PostAsync($"{_comfyBaseUrl}/prompt", content);
            }
            catch (Exception ex)
            {
                throw new Exception(
                    $"Failed to connect to ComfyUI at {_comfyBaseUrl}. Is ComfyUI running? " +
                    "Start it with comfyui.bat.", ex);
            }

            var queueBody = await queueResponse.Content.ReadAsStringAsync();
            if (!queueResponse.IsSuccessStatusCode)
            {
                throw new Exception(
                    $"ComfyUI returned {(int)queueResponse.StatusCode} when queuing the prompt. " +
                    $"Response: {queueBody}");
            }

            string promptId;
            using (var queueDoc = JsonDocument.Parse(queueBody))
            {
                var root = queueDoc.RootElement;

                if (root.TryGetProperty("node_errors", out var nodeErrors) &&
                    nodeErrors.ValueKind == JsonValueKind.Object &&
                    nodeErrors.EnumerateObject().Any())
                {
                    throw new Exception(
                        $"ComfyUI rejected the workflow (check the checkpoint filename '{profile.Checkpoint}' " +
                        $"exists in models/checkpoints, and the sampler '{profile.Sampler}' is valid): " +
                        $"{nodeErrors.GetRawText()}");
                }

                if (!root.TryGetProperty("prompt_id", out var promptIdEl) ||
                    promptIdEl.GetString() is not { Length: > 0 } id)
                {
                    throw new Exception($"ComfyUI did not return a prompt_id: {queueBody}");
                }
                promptId = id;
            }

            var deadline = DateTime.UtcNow + ComfyRenderTimeout;
            while (true)
            {
                if (DateTime.UtcNow > deadline)
                    throw new Exception($"ComfyUI render timed out after {ComfyRenderTimeout.TotalSeconds:0}s (prompt {promptId}).");

                await Task.Delay(ComfyPollInterval);

                var historyBody = await _httpClient.GetStringAsync($"{_comfyBaseUrl}/history/{promptId}");
                using var historyDoc = JsonDocument.Parse(historyBody);

                if (!historyDoc.RootElement.TryGetProperty(promptId, out var entry))
                    continue;

                if (!entry.TryGetProperty("outputs", out var outputs))
                    continue;

                var image = FindFirstImage(outputs);
                if (image == null)
                {
                    var status = entry.TryGetProperty("status", out var st) ? st.GetRawText() : "(no status)";
                    throw new Exception($"ComfyUI finished but returned no image. Status: {status}");
                }

                return await DownloadComfyImageAsync(image.Value);
            }
        }

        private static (string filename, string subfolder, string type)? FindFirstImage(JsonElement outputs)
        {
            foreach (var node in outputs.EnumerateObject())
            {
                if (!node.Value.TryGetProperty("images", out var images) ||
                    images.ValueKind != JsonValueKind.Array)
                    continue;

                foreach (var img in images.EnumerateArray())
                {
                    var filename = img.TryGetProperty("filename", out var f) ? f.GetString() : null;
                    if (string.IsNullOrEmpty(filename)) continue;

                    var subfolder = img.TryGetProperty("subfolder", out var s) ? s.GetString() ?? "" : "";
                    var type = img.TryGetProperty("type", out var t) ? t.GetString() ?? "output" : "output";
                    return (filename, subfolder, type);
                }
            }
            return null;
        }

        private async Task<byte[]> DownloadComfyImageAsync((string filename, string subfolder, string type) image)
        {
            var url =
                $"{_comfyBaseUrl}/view" +
                $"?filename={Uri.EscapeDataString(image.filename)}" +
                $"&subfolder={Uri.EscapeDataString(image.subfolder)}" +
                $"&type={Uri.EscapeDataString(image.type)}";

            return await _httpClient.GetByteArrayAsync(url);
        }

        // Standard 7-node txt2img graph. Checkpoint, steps, CFG, sampler and
        // scheduler come from the given profile, so portraits and scenes render
        // with completely independent models/settings.
        private Dictionary<string, object> BuildComfyWorkflow(
            string positivePrompt, string negativePrompt, int width, int height, long seed,
            string filenamePrefix, ComfyProfile profile)
        {
            return new Dictionary<string, object>
            {
                ["3"] = new
                {
                    class_type = "KSampler",
                    inputs = new Dictionary<string, object>
                    {
                        ["seed"] = seed,
                        ["steps"] = profile.Steps,
                        ["cfg"] = profile.Cfg,
                        ["sampler_name"] = profile.Sampler,
                        ["scheduler"] = profile.Scheduler,
                        ["denoise"] = 1.0,
                        ["model"] = new object[] { "4", 0 },
                        ["positive"] = new object[] { "6", 0 },
                        ["negative"] = new object[] { "7", 0 },
                        ["latent_image"] = new object[] { "5", 0 }
                    }
                },
                ["4"] = new
                {
                    class_type = "CheckpointLoaderSimple",
                    inputs = new Dictionary<string, object> { ["ckpt_name"] = profile.Checkpoint }
                },
                ["5"] = new
                {
                    class_type = "EmptyLatentImage",
                    inputs = new Dictionary<string, object>
                    {
                        ["width"] = width,
                        ["height"] = height,
                        ["batch_size"] = 1
                    }
                },
                ["6"] = new
                {
                    class_type = "CLIPTextEncode",
                    inputs = new Dictionary<string, object>
                    {
                        ["text"] = positivePrompt,
                        ["clip"] = new object[] { "4", 1 }
                    }
                },
                ["7"] = new
                {
                    class_type = "CLIPTextEncode",
                    inputs = new Dictionary<string, object>
                    {
                        ["text"] = negativePrompt,
                        ["clip"] = new object[] { "4", 1 }
                    }
                },
                ["8"] = new
                {
                    class_type = "VAEDecode",
                    inputs = new Dictionary<string, object>
                    {
                        ["samples"] = new object[] { "3", 0 },
                        ["vae"] = new object[] { "4", 2 }
                    }
                },
                ["9"] = new
                {
                    class_type = "SaveImage",
                    inputs = new Dictionary<string, object>
                    {
                        ["filename_prefix"] = filenamePrefix,
                        ["images"] = new object[] { "8", 0 }
                    }
                }
            };
        }

        // --- Config helpers --------------------------------------------------

        private sealed class ComfyProfile
        {
            public string Checkpoint { get; init; } = "";
            public int Steps { get; init; }
            public double Cfg { get; init; }
            public string Sampler { get; init; } = "euler";
            public string Scheduler { get; init; } = "karras";
        }

        private static ComfyProfile ReadProfile(
            IConfiguration cfg, string name,
            string defCheckpoint, int defSteps, double defCfg, string defSampler, string defScheduler)
        {
            var s = cfg.GetSection($"ComfyUI:{name}");

            var checkpoint = s["Checkpoint"];
            if (string.IsNullOrWhiteSpace(checkpoint)) checkpoint = defCheckpoint;

            var sampler = s["Sampler"];
            if (string.IsNullOrWhiteSpace(sampler)) sampler = defSampler;

            var scheduler = s["Scheduler"];
            if (string.IsNullOrWhiteSpace(scheduler)) scheduler = defScheduler;

            return new ComfyProfile
            {
                Checkpoint = checkpoint!,
                Steps = int.TryParse(s["Steps"], out var st) ? st : defSteps,
                Cfg = double.TryParse(s["Cfg"], NumberStyles.Any, CultureInfo.InvariantCulture, out var cf) ? cf : defCfg,
                Sampler = sampler!,
                Scheduler = scheduler!
            };
        }
    }
}
