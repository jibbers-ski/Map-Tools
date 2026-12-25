using System;
using System.Buffers;
using System.Buffers.Text;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Linq;

public class JsonSerializer : ISerializer
{

    class Base64RangeStream : Stream
    {
        readonly Stream source;
        byte[] encoded = ArrayPool<byte>.Shared.Rent(EncodedPieceBytes);
        byte[] decoded = ArrayPool<byte>.Shared.Rent(EncodedPieceBytes / 4 * 3);
        long remainingEncoded;
        int decodedStart;
        int decodedEnd;

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public Base64RangeStream(Stream source, long offset, long length)
        {
            this.source = source;
            source.Position = offset;
            remainingEncoded = length;
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (decodedStart == decodedEnd)
            {
                if (remainingEncoded == 0)
                    return 0;
                int pieceLength = (int) Math.Min(remainingEncoded, EncodedPieceBytes);
                ReadFully(source, encoded, 0, pieceLength);
                remainingEncoded -= pieceLength;
                if (!TryDecodeBase64(encoded.AsSpan(0, pieceLength), decoded, remainingEncoded == 0, out decodedEnd))
                    throw new InvalidDataException("The text is not base64");
                decodedStart = 0;
            }
            int copied = Math.Min(count, decodedEnd - decodedStart);
            Buffer.BlockCopy(decoded, decodedStart, buffer, offset, copied);
            decodedStart += copied;
            return copied;
        }

        public override void Flush() {}
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (encoded != null)
            {
                ArrayPool<byte>.Shared.Return(encoded);
                ArrayPool<byte>.Shared.Return(decoded);
                encoded = decoded = null;
                source.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    public static bool EnableLog;
    const bool LogWarnings = false;
    const int ScanPieceBytes = 1 << 20;
    const int EncodedPieceBytes = 1 << 16;
    const byte Quote = (byte) '"';
    const byte Backslash = (byte) '\\';

    public bool EnableCompression;
    public bool CompactText;

    public float BlobProgress => blobChars == 0 ? 1 : (float) Interlocked.Read(ref decodedBlobChars) / blobChars;

    public bool IsReader => !isWriting;
    public object Data => mainObject.ToString(CompactText ? Formatting.None : Formatting.Indented);

    public string CurrentPath => CurrentObject?.Path ?? "null";
    public int CurrentBlockCount => CurrentObject.Properties().Count();

    private bool isWriting = true;

    private JObject mainObject;
    private Stack<JObject> blockStack = new Stack<JObject>();
    private JObject CurrentObject => blockStack.Count == 0 ? mainObject : blockStack.Peek();

    const int ParallelDecodeMinChars = 512;
    private Dictionary<string, Task<byte[]>> decodeTasks;

    private Func<Stream> blobSource;
    private Stream scannedSource;
    private string blobMarker;
    private List<(long offset, int length, Task<byte[]> task)> blobs;
    private long blobChars;
    private long decodedBlobChars;

    public void Begin(params object[] parameters)
    {
        if (parameters.Length > 0)
            isWriting = (bool)parameters[0];

        if (parameters.Length > 1 && parameters[1] is string or TextReader or Func<Stream>)
        {
            try
            {
                if (parameters[1] is Func<Stream> openSource)
                    LoadLeavingBlobsInSource(openSource);
                else
                    mainObject = parameters[1] is string text ? JObject.Parse(text) : JObject.Load(new JsonTextReader((TextReader)parameters[1]));
                if (!isWriting && blobs == null)
                    StartParallelDecode();
            }
            catch (JsonException e)
            {
                Debug.LogError($"[JsonSerializer] Failed to parse JSON: {e.Message}");
                mainObject = new JObject();
            }
        }

        mainObject ??= new JObject();
    }

    public void Close()
    {
        blockStack.Clear();
        decodeTasks = null;
        scannedSource?.Dispose();
        scannedSource = null;
        blobs = null;
    }

    private void LoadLeavingBlobsInSource(Func<Stream> openSource)
    {
        blobSource = openSource;
        blobMarker = Guid.NewGuid().ToString("N") + ":";
        blobs = new List<(long offset, int length, Task<byte[]> task)>();
        scannedSource = openSource();
        var skeleton = new MemoryStream();
        var piece = ArrayPool<byte>.Shared.Rent(ScanPieceBytes);
        try
        {
            bool inString = false, escaped = false, isValue = false, cut = false;
            byte lastSignificant = 0;
            long pieceOffset = 0, stringStart = 0, skeletonStringStart = 0;
            for (int read; (read = scannedSource.Read(piece, 0, ScanPieceBytes)) > 0; pieceOffset += read)
                for (int position = 0; position < read;)
                {
                    if (!inString)
                    {
                        int quote = piece.AsSpan(position, read - position).IndexOf(Quote);
                        int runEnd = quote < 0 ? read : position + quote;
                        for (int i = runEnd - 1; i >= position; --i)
                            if (piece[i] > ' ')
                            {
                                lastSignificant = piece[i];
                                break;
                            }
                        inString = quote >= 0;
                        int copied = runEnd - position + (inString ? 1 : 0);
                        skeleton.Write(piece, position, copied);
                        position += copied;
                        isValue = lastSignificant == (byte) ':';
                        cut = false;
                        stringStart = pieceOffset + position;
                        skeletonStringStart = skeleton.Length;
                        continue;
                    }

                    int end = position + (escaped ? 1 : 0);
                    bool closed = false;
                    while (end < read && !closed)
                    {
                        int stop = piece.AsSpan(end, read - end).IndexOfAny(Quote, Backslash);
                        end = stop < 0 ? read : end + stop;
                        if (end < read && piece[end] == Backslash)
                            end += 2;
                        else
                            closed = end < read;
                    }
                    escaped = end > read;
                    end = Math.Min(end, read);

                    if (!cut && isValue && pieceOffset + end - stringStart >= ParallelDecodeMinChars)
                    {
                        cut = true;
                        skeleton.SetLength(skeletonStringStart);
                    }
                    if (!cut)
                        skeleton.Write(piece, position, end - position);
                    position = end;
                    if (!closed)
                        continue;

                    if (cut)
                    {
                        long offset = stringStart;
                        int length = (int) (pieceOffset + end - stringStart);
                        var marker = Encoding.ASCII.GetBytes(blobMarker + blobs.Count);
                        skeleton.Write(marker, 0, marker.Length);
                        blobChars += length;
                        blobs.Add((offset, length, Task.Run(() =>
                        {
                            var decoded = DecodeBlob(openSource, offset, length);
                            Interlocked.Add(ref decodedBlobChars, length);
                            return decoded;
                        })));
                    }
                    skeleton.WriteByte(Quote);
                    ++position;
                    inString = false;
                    lastSignificant = Quote;
                }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(piece);
        }
        skeleton.Position = 0;
        mainObject = JObject.Load(new JsonTextReader(new StreamReader(skeleton)));
    }

    private bool TryGetBlob(JToken token, out (long offset, int length, Task<byte[]> task) blob)
    {
        blob = default;
        if (blobs == null || token is not JValue { Value: string text } || !text.StartsWith(blobMarker, StringComparison.Ordinal))
            return false;
        blob = blobs[int.Parse(text.Substring(blobMarker.Length))];
        return true;
    }

    private void StartParallelDecode()
    {
        decodeTasks = new Dictionary<string, Task<byte[]>>();
        foreach (var token in mainObject.Descendants())
        {
            if (token is not JValue jv || jv.Type != JTokenType.String) continue;
            var str = (string) jv.Value;
            if (str == null || str.Length < ParallelDecodeMinChars) continue;
            decodeTasks[jv.Path] = Task.Run(() =>
            {
                try { return DecodeBlob(str); }
                catch { return null; }
            });
        }
        if (decodeTasks.Count == 0)
            decodeTasks = null;
    }

    private static byte[] DecodeBlob(string base64)
    {
        byte[] bytes = Convert.FromBase64String(base64);
        // detect gzip magic header
        if (bytes.Length >= 2 && bytes[0] == 0x1F && bytes[1] == 0x8B)
        {
            using var input = new MemoryStream(bytes);
            using var gz = new GZipStream(input, CompressionMode.Decompress);
            using var output = new MemoryStream();
            gz.CopyTo(output);
            return output.ToArray();
        }
        return bytes;
    }

    private static byte[] DecodeBlob(Func<Stream> openSource, long offset, int length)
    {
        try
        {
            var source = openSource();
            Stream decoded = null;
            try
            {
                var ends = new byte[16];
                var plain = new byte[12];
                source.Position = offset;
                ReadFully(source, ends, 0, 8);
                source.Position = offset + length - 8;
                ReadFully(source, ends, 8, 8);
                if (length % 4 != 0
                    || !TryDecodeBase64(ends.AsSpan(0, 8), plain, false, out _)
                    || !TryDecodeBase64(ends.AsSpan(8, 8), plain.AsSpan(6), true, out int tailBytes))
                    throw new InvalidDataException("The text is not base64");

                bool gzip = plain[0] == 0x1F && plain[1] == 0x8B;
                int size = gzip ? BitConverter.ToInt32(plain, 2 + tailBytes) : length / 4 * 3 - (6 - tailBytes);
                var result = new byte[size];
                decoded = new Base64RangeStream(source, offset, length);
                if (gzip)
                    decoded = new GZipStream(decoded, CompressionMode.Decompress);
                ReadFully(decoded, result, 0, size);
                if (decoded.Read(plain, 0, 1) != 0)
                    throw new InvalidDataException("The data is longer than its gzip trailer says");
                return result;
            }
            finally
            {
                (decoded ?? source).Dispose();
            }
        }
        catch
        {
            try { return DecodeBlob(ReadText(openSource, offset, length)); }
            catch { return null; }
        }
    }

    private static string ReadText(Func<Stream> openSource, long offset, int length)
    {
        using var source = openSource();
        source.Position = offset;
        var bytes = new byte[length];
        ReadFully(source, bytes, 0, length);
        return Encoding.UTF8.GetString(bytes);
    }

    private static void ReadFully(Stream stream, byte[] buffer, int offset, int count)
    {
        while (count > 0)
        {
            int read = stream.Read(buffer, offset, count);
            if (read <= 0)
                throw new EndOfStreamException();
            offset += read;
            count -= read;
        }
    }

    private static bool TryDecodeBase64(ReadOnlySpan<byte> utf8, Span<byte> bytes, bool isFinalBlock, out int written)
    {
        var status = Base64.DecodeFromUtf8(utf8, bytes, out int consumed, out written, isFinalBlock);
        return consumed == utf8.Length && (status == OperationStatus.Done || status == OperationStatus.NeedMoreData && !isFinalBlock);
    }

    public void EnterBlock(string id)
    {
        if (isWriting)
        {
            var newObject = new JObject();
            if (AddValue(id, newObject))
                blockStack.Push(newObject);
        }
        else
        {
            if (TryGet(id, out JObject obj))
                blockStack.Push(obj);
            else
            {
                //Debug.LogWarning($"[Reading JsonSerializer] Couldn't find Block with id '{id}', inserting new..");
                blockStack.Push(new JObject());
            }
        }
    }

    public void ExitBlock()
    {
        if (blockStack.Count > 0)
            blockStack.Pop();
        else
            Debug.LogWarning("[JsonSerializer] Tried to exit block at root");
    }

    public bool TryEnterBlock(string id, bool present)
    {
        if (isWriting)
        {
            if (!present) return false;
            EnterBlock(id);
            return true;
        }
        if (!TryGet<JObject>(id, out _, ignoreWarnings: true)) return false;
        EnterBlock(id);
        return true;
    }

    public bool SerializeBool(string id, bool value = default)
    {
        if (isWriting)
            AddValue(id, value);
        else if (TryGet(id, out bool result))
            return result;
        return value;
    }

    public float SerializeFloat(string id, float value = default)
    {
        if (isWriting)
            AddValue(id, value);
        else if (TryGet(id, out float result))
            return result;
        return value;
    }

    public double SerializeDouble(string id, double value = default)
    {
        if (isWriting)
            AddValue(id, value);
        else if (TryGet(id, out double result))
            return result;
        return value;
    }

    public int SerializeInt(string id, int value = default)
    {
        if (isWriting)
            AddValue(id, value);
        else if (TryGet(id, out int result))
            return result;
        return value;
    }

    public string SerializeString(string id, string value = default)
    {
        if (isWriting)
            AddValue(id, value);
        else if (TryGet(id, out string result))
            return result;
        return value;
    }

    public bool SerializeOptionalBool(string id, bool value, bool defaultValue = false)
    {
        if (isWriting) { if (value != defaultValue) AddValue(id, value); return value; }
        return TryGet(id, out bool result) ? result : defaultValue;
    }

    public float SerializeOptionalFloat(string id, float value, float defaultValue = 0)
    {
        if (isWriting) { if (value != defaultValue) AddValue(id, value); return value; }
        return TryGet(id, out float result) ? result : defaultValue;
    }

    public int SerializeOptionalInt(string id, int value, int defaultValue = 0)
    {
        if (isWriting) { if (value != defaultValue) AddValue(id, value); return value; }
        return TryGet(id, out int result) ? result : defaultValue;
    }

    public string SerializeOptionalString(string id, string value, string defaultValue = null)
    {
        if (isWriting) { if (value != defaultValue) AddValue(id, value); return value; }
        return TryGet(id, out string result) ? result : defaultValue;
    }

    public Vector2 SerializeVector2(string id, Vector2 value = default)
    {
        value.x = SerializeFloat(id + "-x", value.x);
        value.y = SerializeFloat(id + "-y", value.y);
        return value;
    }

    public Vector3 SerializeVector3(string id, Vector3 value = default)
    {
        value.x = SerializeFloat(id + "-x", value.x);
        value.y = SerializeFloat(id + "-y", value.y);
        value.z = SerializeFloat(id + "-z", value.z);
        return value;
    }

    public Vector2 SerializeOptionalVector2(string id, Vector2 value, Vector2 defaultValue = default)
    {
        if (isWriting) { if (value != defaultValue) SerializeVector2(id, value); return value; }
        return TryGet(id + "-x", out float _) ? SerializeVector2(id, defaultValue) : defaultValue;
    }

    public Vector3 SerializeOptionalVector3(string id, Vector3 value, Vector3 defaultValue = default)
    {
        if (isWriting) { if (value != defaultValue) SerializeVector3(id, value); return value; }
        return TryGet(id + "-x", out float _) ? SerializeVector3(id, defaultValue) : defaultValue;
    }

    public Quaternion SerializeQuaternion(string id, Quaternion value)
    {
        value.x = SerializeFloat(id + "-x", value.x);
        value.y = SerializeFloat(id + "-y", value.y);
        value.z = SerializeFloat(id + "-z", value.z);
        value.w = SerializeFloat(id + "-w", value.w);
        return value;
    }

    public Quaternion SerializeOptionalQuaternion(string id, Quaternion value, Quaternion defaultValue = default)
    {
        if (isWriting) { if (value != defaultValue) SerializeQuaternion(id, value); return value; }
        return TryGet(id + "-x", out float _) ? SerializeQuaternion(id, defaultValue) : defaultValue;
    }

    public byte[] SerializeBytes(string id, byte[] data)
    {
        if (isWriting)
        {
            if (data == null)
            {
                AddValue(id, null);
                return null;
            }

            if (EnableCompression)
            {
                byte[] compressed;
                using (var ms = new MemoryStream())
                {
                    using (var gz = new GZipStream(ms, System.IO.Compression.CompressionLevel.Optimal))
                        gz.Write(data, 0, data.Length);
                    compressed = ms.ToArray();
                }
                AddValue(id, Convert.ToBase64String(compressed));
            }
            else
            {
                AddValue(id, Convert.ToBase64String(data));
            }
            return data;
        }
        else
        {
            if (CurrentObject.TryGetValue(id, out JToken blobToken) && TryGetBlob(blobToken, out var blob))
                return blob.task.Result;

            if (TryGet(id, out string base64))
            {
                if (string.IsNullOrEmpty(base64))
                    return null;

                if (decodeTasks != null
                    && CurrentObject.TryGetValue(id, out JToken token)
                    && decodeTasks.TryGetValue(token.Path, out var task))
                {
                    var decoded = task.Result;
                    if (decoded != null)
                        return decoded;
                }

                try
                {
                    return DecodeBlob(base64);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[JsonSerializer] Failed to decode base64 for '{id}': {e.Message}");
                    return null;
                }
            }

            return null;
        }
    }

    public void SerializeArray<T>(string id, ref T[] array, Func<string,T,T> func)
    {
        if(EnableLog) Debug.Log("Serializing Array " + id);
        var count = SerializeInt(id + "-count", array?.Length??0);
        if(IsReader)
            array = new T[count];
        EnterBlock(id);
        if(array != null)
            for(int i = 0; i < array.Length; ++i)
                array[i] = func("value-" + i, array[i]);
        ExitBlock();
    }

    public void SerializeSerializableArray<T>(string id, ref T[] array, Func<T> factory) where T : ISerializable
    {
        if(EnableLog) Debug.Log("Serializing Serializable Array " + id);
        SerializeArray(id, ref array, (eId,current) =>
        {
            EnterBlock(eId);
            if(IsReader)
                current = factory();
            current.Serialize(this);
            ExitBlock();
            return current;
        });
    }

    public void SerializeSerializableDict<T>(string id, ref Dictionary<string,T> dict, Func<string,T> factory, bool enterBlocks) where T : ISerializable
    {
        if(EnableLog) Debug.Log("Serializing Serializable Dict " + id);
        EnterBlock(id);
        if(isWriting)
        {
            foreach(var entry in dict)
            {
                if(enterBlocks) EnterBlock(entry.Key);
                entry.Value.Serialize(this);
                if(enterBlocks) ExitBlock();
            }
        } else
        {
            dict = new();
            foreach(var key in EnumerateKeys())
            {
                if(enterBlocks) EnterBlock(key);
                var newObj = factory(key);
                newObj.Serialize(this);
                dict.Add(key, newObj);
                if(enterBlocks) ExitBlock();
            }
        }
        ExitBlock();
    }

    private bool AddValue(string id, object value)
    {
        if (CurrentObject.ContainsKey(id))
        {
            Debug.LogWarning($"[JsonSerializer] Key '{id}' already taken!");
            return false;
        }

        if(EnableLog) Debug.Log("Setting " + CurrentObject.Path + " > " + id + " to " + value);

        if (value == null)
            CurrentObject[id] = JValue.CreateNull();
        else if (value is JToken token)
            CurrentObject[id] = token;
        else
            CurrentObject[id] = JToken.FromObject(value);

        return true;
    }

    public bool TryGet<T>(string id, out T result, bool ignoreWarnings = false, bool strongTyped = false)
    {
        result = default(T);

        if(EnableLog) Debug.Log("Getting " + CurrentPath + " > " + id );

        if (CurrentObject.TryGetValue(id, out JToken token))
        {
            try
            {
                if (TryGetBlob(token, out var blob))
                    token = new JValue(JsonConvert.DeserializeObject<string>("\"" + ReadText(blobSource, blob.offset, blob.length) + "\""));

                if(strongTyped && ((JValue)token).Value is not T)
                {
                    if(EnableLog) Debug.Log(" => Strong Type Fail: " + ((JValue)token).Value.GetType().ToString());
                    return false;
                }

                // Special handling for JObject
                if (typeof(T) == typeof(JObject) && token.Type == JTokenType.Object)
                {
                    result = (T)(object)token;
                    if(EnableLog) Debug.Log(" => Success " + result);
                    return true;
                }

                result = token.ToObject<T>();
                if(EnableLog) Debug.Log(" => Success " + result);
                return true;
            }
            catch (Exception e)
            {
                if(LogWarnings && !ignoreWarnings)
                    Debug.LogWarning($"[JsonSerializer] Object with id '{id}' could not be converted to '{typeof(T)}': {e.Message}");
                if(EnableLog) Debug.Log(" => Conversion Fail");
                return false;
            }
        }

        if(LogWarnings && !ignoreWarnings)
            Debug.LogWarning($"[JsonSerializer] Couldn't load object of Type '{typeof(T)}' with id '{id}'");
        if(EnableLog) Debug.Log(" => Not Found Fail");
        return false;
    }

    public IEnumerable<string> EnumerateKeys()
    {
        if (isWriting)
            throw new InvalidOperationException("Enumeration only valid in reader mode");

        foreach (var prop in CurrentObject.Properties())
            yield return prop.Name;
    }

    public bool IsType<T>(string id) => TryGet<T>(id, out _, ignoreWarnings:true, strongTyped:true);

}