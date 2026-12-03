// SPDX-License-Identifier: GPL-2.0-only
namespace NekoDrop.Aurora;
public sealed class IntelligenceGlowOptions
{
    public string Mode { get; set; }="AuroraRefined";
    public string Preset { get; set; }="Standard";
    public double Width { get; set; }=64;
    public double Rim { get; set; }=.58;
    public double Band { get; set; }=1.22;
    public double Inward { get; set; }=.83;
    public double Flow { get; set; }=.70;
    public double Breathing { get; set; }=1;
    public double Perturbation { get; set; }=1;
    public double Burst { get; set; }=1.5;
    public double ActivationSeconds { get; set; }=.88;
    public double Settlement { get; set; }=1.3;
    public double DissolveSeconds { get; set; }=.85;
    public double Radius { get; set; }=10;
    public static IntelligenceGlowOptions Create(string name)=>name switch
    {
        "ReferencePort"=>new(){Mode=name,Preset="Reference defaults",Width=40,Rim=1,Band=1,Inward=1,Flow=1,Burst=0,Radius=14},
        "Subtle"=>new(){Preset=name,Width=40,Rim=.42,Band=1,Inward=.70,Burst=.85,Flow=.50},
        "Dramatic"=>new(){Preset=name,Width=88,Rim=.65,Band=1.35,Inward=.95,Burst=2,ActivationSeconds=1.05},
        _=>new()
    };
}
