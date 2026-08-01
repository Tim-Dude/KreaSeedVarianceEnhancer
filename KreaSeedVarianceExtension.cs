using SwarmUI.Core;
using SwarmUI.Utils;
using SwarmUI.Text2Image;
using SwarmUI.Builtin_ComfyUIBackend;
using Newtonsoft.Json.Linq;

namespace TimExtensions.KreaSeedVariance;

public class KreaSeedVarianceExtension : Extension
{
    public static T2IParamGroup KSVGroup;

    public static T2IRegisteredParam<bool> LinkToMainSeed;
    public static T2IRegisteredParam<long> ManualSeed;
    public static T2IRegisteredParam<double> AutoStrengthFactor;
    public static T2IRegisteredParam<double> Strength;
    public static T2IRegisteredParam<double> RandomizePercent;
    public static T2IRegisteredParam<string> NoiseInsert;
    public static T2IRegisteredParam<double> StepsSwitchoverPercent;
    public static T2IRegisteredParam<double> MaskPercent;
    public static T2IRegisteredParam<string> MaskStartsAt;
    public static T2IRegisteredParam<string> NoiseDistribution;
    public static T2IRegisteredParam<string> Granularity;
    public static T2IRegisteredParam<bool> LogToConsole;

    public override void OnInit()
    {
        KSVGroup = new("Krea Seed Variance Enhancer", Toggles: true, Open: false, IsAdvanced: true);

        // --- always-visible: the four dials that actually drive diversity ---

        AutoStrengthFactor = T2IParamTypes.Register<double>(new("Variance Auto Strength", "0 = use manual Strength. 0.5 subtle, 1.0 balanced, 3-5 strong.",
            "1.0", Min: 0, Max: 100, Step: 0.05, Group: KSVGroup, FeatureFlag: "comfyui"));

        RandomizePercent = T2IParamTypes.Register<double>(new("Variance Randomize %", "Higher = more diversity, less prompt adherence.",
            "50", Min: 1, Max: 100, Step: 1, Group: KSVGroup, FeatureFlag: "comfyui"));

        NoiseInsert = T2IParamTypes.Register<string>(new("Variance Noise Insert", "Where in the steps the noise is applied.",
            "noise on beginning steps", GetValues: (_) => ["noise on beginning steps", "noise on ending steps", "noise on all steps", "disabled"],
            Group: KSVGroup, FeatureFlag: "comfyui"));

        StepsSwitchoverPercent = T2IParamTypes.Register<double>(new("Variance Steps Switchover %", "At 8 steps, 25 ~= first 2 steps, 38 ~= first 3 steps.",
            "25", Min: 1, Max: 99, Step: 1, Group: KSVGroup, FeatureFlag: "comfyui"));

        // --- seed handling: stays visible since it governs whether variation happens at all ---

        LinkToMainSeed = T2IParamTypes.Register<bool>(new("Variance Seed Follows Main Seed",
            "If on (default), the variance seed is derived from the main generation Seed. Required for variation between runs, since this node's own randomize/increment control only works in ComfyUI's own UI, not via API.",
            "true", Group: KSVGroup, FeatureFlag: "comfyui"));

        ManualSeed = T2IParamTypes.Register<long>(new("Variance Manual Seed", "Only used when 'Variance Seed Follows Main Seed' is off.",
            "1", Min: 0, Max: long.MaxValue, Group: KSVGroup, FeatureFlag: "comfyui", IsAdvanced: true));

        // --- advanced: one-time tuning knobs and debugging aids ---

        Strength = T2IParamTypes.Register<double>(new("Variance Manual Strength", "Only used when Auto Strength is 0.",
            "20", Min: -4294967295, Max: 4294967295, Step: 0.01, Group: KSVGroup, FeatureFlag: "comfyui", IsAdvanced: true));

        MaskPercent = T2IParamTypes.Register<double>(new("Variance Mask %", "Raise to protect part of the prompt (with Mask Starts At) from noise.",
            "0", Min: 0, Max: 99, Step: 1, Group: KSVGroup, FeatureFlag: "comfyui", IsAdvanced: true));

        MaskStartsAt = T2IParamTypes.Register<string>(new("Variance Mask Starts At", "Which end of the prompt is protected from noise.",
            "beginning", GetValues: (_) => ["beginning", "end"], Group: KSVGroup, FeatureFlag: "comfyui", IsAdvanced: true));

        NoiseDistribution = T2IParamTypes.Register<string>(new("Variance Noise Distribution", "uniform (default) or gaussian (gentler, less break-prone).",
            "uniform", GetValues: (_) => ["uniform", "gaussian"], Group: KSVGroup, FeatureFlag: "comfyui", IsAdvanced: true));

        Granularity = T2IParamTypes.Register<string>(new("Variance Granularity", "values = per-embedding-value noise (default). tokens = whole-token semantic shifts.",
            "values", GetValues: (_) => ["values", "tokens"], Group: KSVGroup, FeatureFlag: "comfyui", IsAdvanced: true));

        LogToConsole = T2IParamTypes.Register<bool>(new("Variance Log To Console", "Print embedding_std / effective_strength / L2_perturbation diagnostics.",
            "false", Group: KSVGroup, FeatureFlag: "comfyui", IsAdvanced: true));

        WorkflowGenerator.AddStep(g =>
        {
            if (!g.UserInput.TryGet(AutoStrengthFactor, out double _))
            {
                return;
            }

            long varianceSeed = g.UserInput.Get(LinkToMainSeed, true)
                ? g.UserInput.Get(T2IParamTypes.Seed) + 777
                : g.UserInput.Get(ManualSeed, 1);

            string node = g.CreateNode("KreaSeedVarianceEnhancer", new JObject()
            {
                ["conditioning"] = g.FinalPrompt,
                ["seed"] = varianceSeed,
                ["auto_strength_factor"] = g.UserInput.Get(AutoStrengthFactor, 1.0),
                ["strength"] = g.UserInput.Get(Strength, 20.0),
                ["randomize_percent"] = g.UserInput.Get(RandomizePercent, 50.0),
                ["noise_insert"] = g.UserInput.Get(NoiseInsert, "noise on beginning steps"),
                ["steps_switchover_percent"] = g.UserInput.Get(StepsSwitchoverPercent, 25.0),
                ["mask_percent"] = g.UserInput.Get(MaskPercent, 0.0),
                ["mask_starts_at"] = g.UserInput.Get(MaskStartsAt, "beginning"),
                ["noise_distribution"] = g.UserInput.Get(NoiseDistribution, "uniform"),
                ["granularity"] = g.UserInput.Get(Granularity, "values"),
                ["log_to_console"] = g.UserInput.Get(LogToConsole, false)
            });

            g.FinalPrompt = [node, 0];

        }, -6.9);

        InstallableFeatures.RegisterInstallableFeature(new("Krea Seed Variance Enhancer",
            "krea-seed-variance", "https://github.com/harukimix/KreaSeedVarianceEnhancer",
            "harukimix", AutoInstall: true));
    }
}