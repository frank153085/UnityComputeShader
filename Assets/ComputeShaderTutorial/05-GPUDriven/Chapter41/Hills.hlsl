#ifndef GRASS_HILLS_INCLUDED
#define GRASS_HILLS_INCLUDED
float TerrainHeight(float2 p)
{
    return 0.32 * sin(0.54 * p.x + 0.38 * p.y) + 0.23 * cos(0.7 * p.y - 0.25 * p.x);
}
#endif
