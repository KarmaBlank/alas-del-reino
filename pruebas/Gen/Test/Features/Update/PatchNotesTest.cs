// Traducido de test/features/update/patch_notes_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Update;

public static partial class PatchNotesTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("lista las notas por versión, la más nueva primero", () =>
        {
            var e = PatchNotesLib.PatchNotesFrom(DartList<string>.Of(new string[]
            {
                "docs/release_notes/v0.1.0.md",
                "docs/release_notes/v0.10.0.md",
                "docs/release_notes/v0.2.0.md",
                "docs/release_notes/borrador.md",
                "assets/otra/v9.9.9.md",
            }));
            Comprobar.Expect(e.Map((System.Func<PatchNoteEntry, string>)((PatchNoteEntry x) => x.Version)), DartList<string>.Of(new string[] { "0.10.0", "0.2.0", "0.1.0" }));
        });
        Comprobar.Test("NUEVO: hay notas más nuevas que las vistas", () =>
        {
            var e = PatchNotesLib.PatchNotesFrom(DartList<string>.Of(new string[] { "docs/release_notes/v0.2.0.md" }));
            Comprobar.Expect(PatchNotesLib.HasUnseenPatchNotes(e, ""), Comprobar.IsTrue);
            Comprobar.Expect(PatchNotesLib.HasUnseenPatchNotes(e, "0.1.0"), Comprobar.IsTrue);
            Comprobar.Expect(PatchNotesLib.HasUnseenPatchNotes(e, "0.2.0"), Comprobar.IsFalse);
            Comprobar.Expect(PatchNotesLib.HasUnseenPatchNotes(new DartList<PatchNoteEntry>(), ""), Comprobar.IsFalse);
        });
        Comprobar.Test("markdown simple: encabezados, viñetas y párrafos", () =>
        {
            var b = PatchNotesLib.ParsePatchNotes(("# Alas del Reino v0.1.0\n\nHola **mundo**.\n\n" + "## El mundo\n\n- Un planeta\n  entero.\n  - sub\n"));
            Comprobar.Expect(b.Map((System.Func<NoteBlock, string>)((NoteBlock x) => x.ToString())), DartList<string>.Of(new string[]
            {
                "heading(1): Alas del Reino v0.1.0",
                "paragraph(0): Hola mundo.",
                "heading(2): El mundo",
                "bullet(0): Un planeta entero.",
                "bullet(1): sub",
            }));
        });
        Comprobar.Test("hay notas de la versión actual y empiezan con su título", () =>
        {
            var f = new DartFile($"docs/release_notes/v{AppVersionLib.AppVersion}.md");
            Comprobar.Expect(f.ExistsSync(), Comprobar.IsTrue, reason: "Cada versión trae sus notas (distribution.md §6)");
            var first = ((NoteBlock)(object)PatchNotesLib.ParsePatchNotes(f.ReadAsStringSync()).First);
            // El título cambió a Worldloom; las notas viejas dicen Alas del Reino.
            Comprobar.Expect(first.Text, Comprobar.Matches(new DartRegExp("^(Worldloom|Alas del Reino) v")));
            Comprobar.Expect(first.Text, Comprobar.EndsWith($"v{AppVersionLib.AppVersion}"));
        });
        Comprobar.Test("guarda la versión vista", async () =>
        {
            var dir = await DartDirectory.SystemTemp.CreateTemp("alas_notas");
            Comprobar.AddTearDown(() => dir.Delete(recursive: true));
            var store = new PatchNotesStore(file: new DartFile($"{dir.Path}/sub/notas.json"));
            Comprobar.Expect(store.LoadSeen(), "");
            store.SaveSeen("0.1.0");
            Comprobar.Expect(store.LoadSeen(), "0.1.0");
        });
    }
}
