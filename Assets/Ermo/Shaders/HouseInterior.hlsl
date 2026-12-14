#ifndef ERMO_HOUSE_INTERIOR_INCLUDED
#define ERMO_HOUSE_INTERIOR_INCLUDED

// All inputs are per-house material properties. Unconfigured/exterior materials remain identity.
float3 ErmoRoomLighting(float3 world, float3 normal, float3 sunDirection)
{
    if (_ErmoInteriorEnabled < .5) return float3(1, 1, 0);
    float3 localNormal = normalize(mul((float3x3)_ErmoInteriorWorldToLocal, normal));
    float3 positionLS = mul(_ErmoInteriorWorldToLocal, float4(world, 1)).xyz;
    // Sample air on the visible side, including doors/shutters recessed into the .25 m walls.
    // Outward-facing facade normals move OUT of the room, not through the wall into it.
    float3 air = positionLS + localNormal * .15;
    if (_ErmoInteriorCylinder.z > .001)
    {
        // Round tanks (cisterns): the box above would swallow the whole dome,
        // so use the actual inner volume. Outward-facing shell faces and the
        // dome above the rim stay in daylight even when they fall inside it.
        float2 offset = air.xz - _ErmoInteriorCylinder.xy;
        float2 surface = positionLS.xz - _ErmoInteriorCylinder.xy;
        float radius = _ErmoInteriorCylinder.z;
        if (dot(offset, offset) > radius * radius) return float3(1, 1, 0);
        if (air.y < _ErmoInteriorMin.y || air.y > _ErmoInteriorMax.y) return float3(1, 1, 0);
        float normalLength = length(localNormal.xz);
        if (normalLength > .01 &&
            dot(localNormal.xz / normalLength, surface / max(length(surface), .0001)) > .12)
            return float3(1, 1, 0);
        if (localNormal.y > .15) return float3(1, 1, 0);
    }
    else
    {
        if (any(air < _ErmoInteriorMin.xyz) || any(air > _ErmoInteriorMax.xyz)) return float3(1, 1, 0);
        if (_ErmoInteriorCeiling.w > .5 &&
            air.y > _ErmoInteriorCeiling.y - abs(air.x - _ErmoInteriorCeiling.x) * _ErmoInteriorCeiling.z)
            return float3(1, 1, 0);
        // A sloping roof's exterior can lie over the room footprint, but is NOT an interior surface.
        if (_ErmoInteriorRoof > .5 && localNormal.y >= -.05) return float3(1, 1, 0);
    }

    // Retain a little readable fill even with every aperture shut.
    float ambient = .10;
    float direct = 0;
    float3 ray = normalize(mul((float3x3)_ErmoInteriorWorldToLocal, sunDirection));
    for (int i = 0; i < _ErmoPortalCount; i++)
    {
        float opening = saturate(_ErmoPortalMin[i].w);
        if (opening <= .001) continue;
        float3 low = _ErmoPortalMin[i].xyz;
        float3 high = _ErmoPortalMax[i].xyz;
        float3 center = (low + high) * .5;
        float3 size = high - low;
        bool xPlane = size.x < size.z;
        float3 nearest = clamp(air, low, high);
        float distanceToOpening = length(air - nearest);
        float area = size.y * (xPlane ? size.z : size.x);
        // A soft tail carries aperture light into the room instead of cutting it off nearby.
        float reach = max(1.5, sqrt(area) * 2.5);
        float relativeDistance = distanceToOpening / reach;
        float falloff = rcp(1 + relativeDistance * relativeDistance);
        // Small room-wide bounce approximates light reflected by the interior walls.
        float bounce = .08 * saturate(area);
        ambient += opening * (falloff * .85 + bounce);

        // Direct sunlight only travels along rays that actually cross an open aperture.
        float direction = xPlane ? ray.x : ray.z;
        float planeDistance = xPlane ? center.x - air.x : center.z - air.z;
        if (abs(direction) < .0001) continue;
        float t = planeDistance / direction;
        float3 hit = air + ray * t;
        bool withinWidth = xPlane ? (hit.z >= low.z && hit.z <= high.z) : (hit.x >= low.x && hit.x <= high.x);
        if (t > 0 && withinWidth && hit.y >= low.y && hit.y <= high.y)
            direct = max(direct, opening);
    }
    return float3(saturate(ambient), direct, 1);
}
#endif
