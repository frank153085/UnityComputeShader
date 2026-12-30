#ifndef TUTORIAL_DEPTH_COMMON_INCLUDED
#define TUTORIAL_DEPTH_COMMON_INCLUDED

// 正交投影，格子左下角为原点。每堵墙的边界恰好落在整数格线上。
int _WallX;
int4 WallRect(int index)
{
    if (index == 0) return int4(1, 1, 5, 7);
    if (index == 1) return int4(_WallX, 3, _WallX + 8, 13);
    return int4(11, 10, 15, 15);
}

float WallDistance(int index)
{
    return (index + 1) * 0.25;
}

#ifdef BUILD_HIZ
RWStructuredBuffer<float> _Depth;
int _Width, _SrcOffset, _DstOffset, _Reversed;

float FirstSurface(int2 cell)
{
    float nearest = 1.0;
    [unroll]
    for (int i = 0; i < 3; i++)
    {
        int4 r = WallRect(i);
        if (all(cell >= r.xy) && all(cell < r.zw))
            nearest = min(nearest, WallDistance(i));
    }
    return _Reversed != 0 ? 1.0 - nearest : nearest;
}

float Farthest(float a, float b)
{
    return _Reversed != 0 ? min(a, b) : max(a, b);
}

[numthreads(8, 8, 1)]
void BuildDepth(uint3 id : SV_DispatchThreadID)
{
    if (any(id.xy >= (uint)_Width)) return;
    int2 p = int2(id.xy);
    int dst = _DstOffset + p.y * _Width + p.x;
    if (_DstOffset == 0)
    {
        _Depth[dst] = FirstSurface(p);
        return;
    }

    // 上一级边长是本级的两倍。取四个子格中离相机最远的第一层表面。
    int stride = _Width * 2;
    int a = _SrcOffset + (2 * p.y) * stride + 2 * p.x;
    float lo = Farthest(_Depth[a], _Depth[a + 1]);
    float hi = Farthest(_Depth[a + stride], _Depth[a + stride + 1]);
    _Depth[dst] = Farthest(lo, hi);
}
#endif
#endif
