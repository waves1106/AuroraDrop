// SPDX-License-Identifier: GPL-2.0-only
namespace NekoDrop.Aurora;
public sealed class SpectralOptions
{
    public int WaveCount { get; set; }=3;
    public double Spacing { get; set; }=.34;
    public double Curvature { get; set; }=.22;
    public double WaveSpeed { get; set; }=170;
    public double CoreWidth { get; set; }=1.3;
    public double BodyWidth { get; set; }=12;
    public double BloomRadius { get; set; }=24;
    public double BloomStrength { get; set; }=.8;
    public double Saturation { get; set; }=1.12;
    public double OrbRadius { get; set; }=172;
    public double OrbFlowSpeed { get; set; }=.7;
    public double OrbDeformation { get; set; }=.035;
}
