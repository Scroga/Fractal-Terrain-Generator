using CommandLine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TerrainGenerator;

public class ArgsParser
{
  [Option('w', "width", Required = false, Default = 800, HelpText = "Window width in pixels.")]
  public int WindowWidth { get; set; } = 800;

  [Option('h', "height", Required = false, Default = 600, HelpText = "Window height in pixels.")]
  public int WindowHeight { get; set; } = 600;

  [Option('t', "texture", Required = false, Default = "", HelpText = "User-defined height-map texture.")]
  public string TextureFile { get; set; } = "";

  [Option('s', "scale", Required = false, Default = 0.2f, HelpText = "User-defined height-map scale.")]
  public float HeightMapScale { get; set; } = 0.2f;

  [Option('g', "grid-size", Required = false, Default = (uint)4, HelpText = "Number of terrain instances per side (NxN grid).")]
  public uint TerrainGridSize { get; set; } = (uint)4;
}
