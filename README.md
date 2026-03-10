# Fractal Terrain Generator

This project implements fractal terrain generation using a subdivision algorithm. Starting from a coarse triangle mesh, 
the terrain is progressively refined by inserting new vertices and applying random displacement scaled by a Hausdorff coefficient. 
The terrain is rendered in an interactive 3D scene using OpenGL via the Silk.NET library, and users can control the level of 
subdivision and terrain roughness through keyboard commands.


## Command line arguments
| short       | long               | description                                                 | mandatory |
| ----------- | ------------------ | ----------------------------------------------------------- | ----------|
| -w <int>    | --width <int>      | Window width in pixels (default 800)                        | No        |
| -h <int>    | --height <int>     | Window height in pixels (default 600)                       | No        |
| -t <string> | --texture <string> | User-defined height-map texture file                        | No        |
| -s <float>  | --scale <float>    | Height-map vertical scale factor (default 0.2)              | No        |
| -g <uint>   | --grid-size <uint> | Number of terrain instances per side (NxN grid, default 4)  | No        |

### Examples
```
-w 1920 -h 1080 -g 21 -s 0.2 -t HeightMaps\01.png
```
<img src="Examples/01.jpg" style="width: 50%; height: auto;" />


```
-w 1920 -h 1080 -g 21 -s 0.25 -t HeightMaps\02.png
```
<img src="Examples/02.jpg" style="width: 50%; height: auto;" />

## Keyboard and Mouse Controls

### Camera Movement
| Key           | Description                                 |
| ------------- | ------------------------------------------- |
| W / A / S / D | Move camera (forward / left / back / right) |
| Q / E         | Move camera (down / up)                     |
| Mouse move    | Rotate camera                               |
| Mouse wheel   | Zoom in / out                               |

### Terrain Control (Arrows)
| Key   | Description                                       |
| ----- | ------------------------------------------------- |
| Up    | Subdivide terrain (increase recursion level)      |
| Down  | Undivide terrain (decrease recursion level)       |
| Left  | Decrease Hausdorff coefficient (smoother terrain) |
| Right | Increase Hausdorff coefficient (rougher terrain)  |


## Program overview
The program has main class `TerrainProgram` which handles input, sets up the terrain together with other helper data, and draws the scene. There is also an implemented `Camera` class which works as a standard first-person camera using the WASD keys and Q and E to move down and up. The `TerrainObject` class provides all necessary computations and enables terrain modification.

All program statistics such as FPS and current subdivision level are displayed in the window title bar.

The TerrainObject class contains static buffers for UV texture coordinates (which remain unchanged during program execution) and indices, which are precomputed for all subdivision levels using the maximum subdivision level set in the constructor. This class also holds dictionaries (`_verticesRanges`, `_indicesRanges`) which store ranges of two numbers for the corresponding recursion level. These numbers represent the offset of the data and its count, which enables easy switching between index ranges and determines which range of vertices should be recomputed when the terrain changes. These dictionaries with ranges are precomputed, as well as the static buffers.

## Algorithm overview
The main subdivision algorithm works as follows: for the `CurrentSubdivisionLevel`, it retrieves the subrange of indices for the current subdivision level, then iterates through this range and updates the vertices to which these indices point. There are three lists with vertex data: `_vertexPos`, `_vertexColors`, and `_vertexNormals`, which allow storing all generated vertex data which are packed into one array of floats on dynamic vertex buffer update. On undivide, these lists are not changed, the program only changes the index range used to draw the vertex data, but the lists are still used to update data in the vertex buffer.

Vertex positions are updated using the midpoint algorithm. When the terrain changes, it rewrites only the range for the current subdivision level. Vertex colors are also updated only for the current subdivision level, they are set based on the Y value (height) of each vertex. The color computations are implemented in the static class `MeshColorizer`. Vertex normal vectors are updated for all vertices that are drawn. In other words, all vertices used by the current and lower subdivision levels are recomputed during subdivision.

## Loading from height map
The terrain can be loaded from a height map. A specific height map requires its own tuning of `HeightScale`. Firstly, `HeightScale` was made changeable in the same way as the `HausdorffCoefficient`, but it did not look correct during subdivision for different `HeightScale` values. Therefore, `HeightScale` can currently be set only as a command-line argument and remain constant during program run.

The program loads the height map texture using `ImageSharp`. The vertex height is determined using its UV coordinates, which allows finding the nearest pixels in the height map and interpolating them to compute the vertex height.

## Instancing
The program uses an instance buffer for instancing. The instance buffer is precomputed during terrain object construction. This precomputed data contains four numbers for each instance: (`pos_x`, `pos_z`, `scale_x`, `scale_z`) where `pos` data are used to translate specific instance of terrain and `scale` data are used to mirror it along a needed axis. This data is set as a vertex attribute that differs for each terrain instance. In the terrain shader, this data is located at layout locations 4 and 5, named `vOffset` and `vScale`, and is used in the vertex shader to set the instance position and scale.

## Debug
An additional shader program is implemented to draw normal vectors for debugging purposes.
* Note: The normals appear correctly on the terrain only if the terrain grid size is an even number.

<img src="Examples/normals.jpg" style="width: 50%; height: auto;" />
