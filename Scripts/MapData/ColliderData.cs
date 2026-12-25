using System;
using UnityEngine;

namespace Jibbers.MapTools
{

    public enum ColliderShape { Box, Sphere, Capsule, Mesh }
    public enum SurfaceType { Generic, Snow, Jib }
    public enum SurfaceMaterial { Rail, Rock, Concrete, GrassDirt, Cable, WoodRough, WoodSmooth, PlasticDense, PlasticHollow, SteelDense, SteelHollow }

    public static class SurfaceMaterials
    {
        public static bool AllowedOnJibs(this SurfaceMaterial material) => material != SurfaceMaterial.Rock && material != SurfaceMaterial.GrassDirt;
    }

    public class ColliderData : ISerializable
    {

        public ColliderShape shape;
        public SurfaceType surfaceType;

        public Vector3 localPosition;
        public Vector3 localRotation;
        public Vector3 localScale;

        public Vector3 center;
        public Vector3 size;
        public float radius;
        public float height;
        public int direction;
        public string meshRef;

        public ColliderData() {}

        public void Serialize(ISerializer serializer)
        {
            shape       = (ColliderShape) serializer.SerializeOptionalInt("shape", (int) shape);
            surfaceType = (SurfaceType) serializer.SerializeOptionalInt("surface-type", (int) surfaceType);

            localPosition = serializer.SerializeVector3("local-position", localPosition);
            localRotation = serializer.SerializeOptionalVector3("local-rotation", localRotation);
            localScale    = serializer.SerializeVector3("local-scale", localScale);

            center    = serializer.SerializeOptionalVector3("center", center);
            size      = serializer.SerializeOptionalVector3("size", size);
            radius    = serializer.SerializeOptionalFloat("radius", radius);
            height    = serializer.SerializeOptionalFloat("height", height);
            direction = serializer.SerializeOptionalInt("direction", direction);
            meshRef   = serializer.SerializeOptionalString("mesh-ref", meshRef ?? "", "");
        }

    }

}
