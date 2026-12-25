using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Jibbers.MapTools
{

    public class MapData : ISerializable
    {

        public const int MaxIdLength = 36;

        public string id;
        public string name;
        public string version = Utility.Version;
        public string modVersion = "1.0";
        public string author;
        public string remixAuthors;
        public string remixIds;
        public float scale = 1;

        public MapTerrainChunkData[] chunks;
        public SpawnPointData[] spawnPoints;

        public Vector3 camStartPosition;
        public bool allowBackgroundMountains;

        public bool overrideTime;
        public float dayTime;
        public float dayTimeHours = -1;
        public float sunAngle;
        public string thumbnail;

        public Dictionary<string, MeshData> meshLibrary;
        public Dictionary<string, TextureData> textureLibrary;
        public Dictionary<string, CustomMapObjectMaterialData> materialLibrary;

        public bool headerOnly;

        public static bool IsValidId(string id)
            => !string.IsNullOrEmpty(id) && id.Length <= MaxIdLength
                && id.All(c => c is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= '0' and <= '9') or '-' or '_');

        public static string IdFromName(string name)
        {
            var id = new System.Text.StringBuilder();
            foreach(var c in (name ?? "").ToLowerInvariant())
            {
                if(c is (>= 'a' and <= 'z') or (>= '0' and <= '9'))
                    id.Append(c);
                else if(id.Length > 0 && id[id.Length - 1] != '-')
                    id.Append('-');
            }
            var result = id.ToString();
            if(result.Length > MaxIdLength)
                result = result[..MaxIdLength];
            return result.TrimEnd('-');
        }

        public void Serialize(ISerializer serializer)
        {
            id = serializer.SerializeString("id", id);
            name = serializer.SerializeString("name", name);
            version = serializer.SerializeString("version", version);
            modVersion = serializer.SerializeString("mod-version", modVersion);
            author = serializer.SerializeString("author", author ?? "");
            remixAuthors = serializer.SerializeString("remix-authors", remixAuthors ?? "");
            remixIds = serializer.SerializeString("remix-ids", remixIds ?? "");
            scale = serializer.SerializeFloat("scale", scale);

            camStartPosition = serializer.SerializeVector3("cam-start-position", camStartPosition);
            allowBackgroundMountains = serializer.SerializeBool("allow-background-mountains", allowBackgroundMountains);

            overrideTime = serializer.SerializeBool("override-time", overrideTime);
            dayTime = serializer.SerializeFloat("day-time", dayTime);
            thumbnail = serializer.SerializeString("thumbnail", thumbnail ?? "");
            if (serializer.IsReader || dayTimeHours >= 0)
                dayTimeHours = serializer.SerializeFloat("day-time-hours", dayTimeHours);
            sunAngle = serializer.SerializeFloat("sun-angle", sunAngle);

            if(!headerOnly)
            {
                if (serializer.IsWriter)
                    BuildMaterialLibrary();
                serializer.SerializeSerializableArray("chunks", ref chunks, () => new MapTerrainChunkData());
                serializer.SerializeSerializableArray("spawnpoints", ref spawnPoints, () => new SpawnPointData());

                meshLibrary ??= new Dictionary<string, MeshData>();
                textureLibrary ??= new Dictionary<string, TextureData>();
                serializer.SerializeSerializableDict("mesh-library", ref meshLibrary, k => new MeshData(), true);
                serializer.SerializeSerializableDict("texture-library", ref textureLibrary, k => new TextureData(), true);
                serializer.SerializeSerializableDict("material-library", ref materialLibrary, k => new CustomMapObjectMaterialData(), true);
                if (serializer.IsReader)
                    foreach (var part in AllParts())
                        part.ResolveMaterials(materialLibrary);
            }
        }

        IEnumerable<CustomMapObjectPartData> AllParts()
        {
            foreach (var chunk in chunks ?? Array.Empty<MapTerrainChunkData>())
            {
                foreach (var customObject in chunk.customObjects ?? Array.Empty<CustomMapObjectData>())
                    foreach (var part in customObject.parts ?? Array.Empty<CustomMapObjectPartData>())
                        yield return part;
                foreach (var prototype in chunk.treePrototypes ?? Array.Empty<TreePrototypeData>())
                    foreach (var part in prototype.parts ?? Array.Empty<CustomMapObjectPartData>())
                        yield return part;
            }
        }

        void BuildMaterialLibrary()
        {
            materialLibrary = new Dictionary<string, CustomMapObjectMaterialData>();
            var keysByContent = new Dictionary<string, string>();
            foreach (var part in AllParts())
            {
                part.materialRefs = part.materials?.Select(material =>
                {
                    var contentWriter = new JsonSerializer { CompactText = true };
                    contentWriter.Begin(true);
                    material.Serialize(contentWriter);
                    string content = (string) contentWriter.Data;
                    if (!keysByContent.TryGetValue(content, out var key))
                    {
                        key = "material-" + materialLibrary.Count;
                        keysByContent[content] = key;
                        materialLibrary[key] = material;
                    }
                    return key;
                }).ToArray();
            }
        }

    }

}