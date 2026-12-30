using System;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CMNEdit;
using CMNEdit.Windows.Common.DE;
using HActLib;


namespace CMNEdit
{
    internal static class DENodeElementSEWindow
    {
        public static void Draw(Form1 form, Node node)
        {
            DEElementSE inf = node as DEElementSE;

            PropertyEditorBuilder.CreateSpace(25);
            PropertyEditorBuilder.CreateHeader("Sound Effect");

            if (CMN.VersionGreater(Form1.curVer, GameVersion.Yakuza6Demo))
                PropertyEditorBuilder.CreateComboBox("Version", inf.SEVer, Enum.GetNames(typeof(DEElementSE.Versions)), delegate (int val) { inf.SEVer = val; });

            PropertyEditorBuilder.CreateInput("Cuesheet ID", inf.CueSheet.ToString(), delegate (string val) { inf.CueSheet = ushort.Parse(val); Form1.EditingNode.Update(); }, NumberBox.NumberMode.Ushort);
            PropertyEditorBuilder.CreateInput("Sound ID", inf.SoundIndex.ToString(), delegate (string val) { inf.SoundIndex = ushort.Parse(val); Form1.EditingNode.Update(); }, NumberBox.NumberMode.Ushort);
            PropertyEditorBuilder.CreateInput("Sound Unknown Flag", inf.Unk.ToString(), delegate (string val) { inf.Unk = byte.Parse(val); Form1.EditingNode.Update(); }, NumberBox.NumberMode.Byte);
            PropertyEditorBuilder.CreateInput("Flag?", inf.Flags.ToString(), delegate (string val) { inf.Flags = byte.Parse(val); }, NumberBox.NumberMode.Byte);

            PropertyEditorBuilder.CreateInput("Near Decay Distance", inf.CustomDecayNearDist.ToString(CultureInfo.InvariantCulture), delegate (string val) { inf.CustomDecayNearDist = Utils.InvariantParse(val); }, NumberBox.NumberMode.Float);
            PropertyEditorBuilder.CreateInput("Near Decay Volume", inf.CustomDecayNearVol.ToString(CultureInfo.InvariantCulture), delegate (string val) { inf.CustomDecayNearVol = Utils.InvariantParse(val); }, NumberBox.NumberMode.Float);

            PropertyEditorBuilder.CreateInput("Far Decay Distance", inf.CustomDecayFarDist.ToString(CultureInfo.InvariantCulture), delegate (string val) { inf.CustomDecayFarDist = Utils.InvariantParse(val); }, NumberBox.NumberMode.Float);
            PropertyEditorBuilder.CreateInput("Far Decay Volume", inf.CustomDecayFarVol.ToString(CultureInfo.InvariantCulture), delegate (string val) { inf.CustomDecayFarVol = Utils.InvariantParse(val); }, NumberBox.NumberMode.Float);

            PropertyEditorBuilder.CreateInput("Volume", inf.Volume.ToString(), delegate (string val) { inf.Volume = int.Parse(val); }, NumberBox.NumberMode.Int);

            PropertyEditorBuilder.CreateInput("Unk1", inf.Unk1.ToString(), delegate (string val) { inf.Unk1 = int.Parse(val); }, NumberBox.NumberMode.Int);
            PropertyEditorBuilder.CreateInput("Unk2", inf.Unk2.ToString(CultureInfo.InvariantCulture), delegate (string val) { inf.Unk2 = Utils.InvariantParse(val); }, NumberBox.NumberMode.Float);
            PropertyEditorBuilder.CreateInput("Unk3", inf.Unk3.ToString(), delegate (string val) { inf.Unk3 = int.Parse(val); }, NumberBox.NumberMode.Int);
            PropertyEditorBuilder.CreateInput("Unk4", inf.Unk4.ToString(CultureInfo.InvariantCulture), delegate (string val) { inf.Unk4 = Utils.InvariantParse(val); }, NumberBox.NumberMode.Float);
            PropertyEditorBuilder.CreateInput("Unk5", inf.Unk5.ToString(), delegate (string val) { inf.Unk5 = int.Parse(val); }, NumberBox.NumberMode.Int);
        }
    }
}
