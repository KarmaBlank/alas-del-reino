// Traducido de test/features/update/sha256_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Update;

public static partial class Sha256TestLib
{

    public static void MainOf()
    {
        Comprobar.Test("vectores de FIPS 180-4", () =>
        {
            Comprobar.Expect(Sha256.Of(new DartList<long>()), "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855");
            Comprobar.Expect(Sha256.Of(D.Wide(D.Ascii.Encode("abc"))), "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad");
            Comprobar.Expect(Sha256.Of(D.Wide(D.Ascii.Encode("abcdbcdecdefdefgefghfghighijhijkijkljklmklmnlmnomnopnopq"))), "248d6a61d20638b8e5c026930c3e6039a33ce45964ff2167f6ecedd419db06c1");
        });
        Comprobar.Test("por trozos = de una vez (cruza bloques de 64)", () =>
        {
            var data = DartList<long>.Generate(1000003L, (long i) => (i * 31 + 7) & 0xff);
            var h = new Sha256();
            for (long i = 0; i < data.Length; i += 4097L)
            {
                h.Add(data.Sublist(i, (i + 4097 > data.Length) ? data.Length : i + 4097));
            }
            Comprobar.Expect(h.Close(), Sha256.Of(data));
            // Un millón de 'a' (vector largo conocido).
            Comprobar.Expect(Sha256.Of(DartList<long>.Filled(1000000L, 0x61L)), "cdc76e5c9914fb9281a1c7e284d73e67f1809a48a497200e046d39ccc7112cd0");
        });
        Comprobar.Test("archivo .sha256 estilo sha256sum", () =>
        {
            const string hex = "E3B0C44298FC1C149AFBF4C8996FB92427AE41E4649B934CA495991B7852B855";
            Comprobar.Expect(Sha256Lib.ParseSha256File($"{hex}  AlasDelReino-Setup-0.1.0.exe\n"), DartString.ToLowerCase(hex));
            Comprobar.Expect(Sha256Lib.ParseSha256File(hex), DartString.ToLowerCase(hex));
            Comprobar.Expect(Sha256Lib.ParseSha256File("no hay hash"), Comprobar.IsNull);
        });
    }
}
