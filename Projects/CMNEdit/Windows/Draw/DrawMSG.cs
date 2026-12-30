#nullable disable

using YakuzaDataTypes.MSG;
using System;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace CMNEdit
{
    internal static partial class DrawMSG
    {
        public static void DrawEvent(Form1 form, TreeNodeMsgEvent evt)
        {
            PropertyEditorBuilder.CreateHeader("Event");
            PropertyEditorBuilder.CreateMultilineInput("Value", evt.Event.Value.ToString(), SetValue, 100);
            PropertyEditorBuilder.CreateButton("Auto Generate Pauses", GeneratePauses);

            PropertyEditorBuilder.CreateHeader("Face Animation");
            DrawMouthTrack(form, evt.Event);

            void SetValue(string value)
            {
                evt.Event.Value = value;
                evt.Text = value;
            }

            void GeneratePauses()
            {
                for (int i = 0; i < evt.Event.Value.Length; i++)
                {
                    ushort pauseLength = i == evt.Event.Value.Length - 1 ? (ushort)20 : evt.Event.Value[i] switch
                    {
                        '!' or '?' or '.' => (ushort)12,
                        ',' => (ushort)10,
                        _ => (ushort)0
                    };

                    if (pauseLength == 0)
                    {
                        continue;
                    }

                    var game = (YakuzaDataTypes.Game)Enum.Parse(typeof(YakuzaDataTypes.Game), Form1.curGame.ToString());
                    var pause = new MsgPropSpeechPause { PropType = Msg.GetIDForPropType("SpeechPause", game), PauseLength = pauseLength, PausePosition = (ushort)(i + 1) };
                    evt.Nodes.Add(new TreeNodeMsgProperty(pause));
                }
            }
        }

        private static void DrawMouthTrack(Form1 form, MsgEvent page)
        {
            uint framesPerPose = 3;
            if (page.FaceAnimation is { Type: > 1 } unknown)
            {
                PropertyEditorBuilder.CreateInput("Mouth track", $"Unknown type {unknown.Type}", null, readOnly: true);
                return;
            }

            long frameCount = page.FaceAnimation?.Runs.Sum(run => (long)run.FrameCount) ?? 0;
            var length = PropertyEditorBuilder.CreateInput("Mouth track", $"{frameCount} frames", null, readOnly: true);
            var input = PropertyEditorBuilder.CreateInput("Poses (a, i, u, e, o, .)", "", null);
            input.PlaceholderText = "3 frames per pose. Use . to close the mouth.";
            PropertyEditorBuilder.CreateButton("Generate Mouth Track", GenerateFromPoses);

            var text = PropertyEditorBuilder.CreateMultilineInput("Text for mouth track", page.Value, null, 45);
            PropertyEditorBuilder.CreateButton("Generate from Text", GenerateFromText);

            void GenerateFromPoses()
            {
                string poses = input.Text.Trim().ToLowerInvariant();
                if (poses.Length == 0 || poses.Any(pose => !"aiueo.".Contains(pose)))
                {
                    MessageBox.Show(form, "Enter mouth poses using a, i, u, e, o and .", "Mouth Track");
                    return;
                }

                ApplyPoses(poses);
            }

            void GenerateFromText()
            {
                string poses = PosesFromText(text.Text);
                if (poses.Length == 0)
                {
                    MessageBox.Show(form, "Enter text containing a vowel to generate a mouth track.", "Mouth Track");
                    return;
                }

                input.Text = poses;
                ApplyPoses(poses);
            }

            void ApplyPoses(string poses)
            {
                var track = new MsgFaceAnimationChunk { Type = 1 };

                for (int start = 0; start < poses.Length;)
                {
                    char pose = poses[start];
                    int end = start + 1;

                    while (end < poses.Length && poses[end] == pose)
                    {
                        end++;
                    }

                    track.Runs.Add(new MsgMouthShapeRun { Shape = pose, FrameCount = (uint)(end - start) * framesPerPose });
                    start = end;
                }

                page.FaceAnimation = track;
                length.Text = $"{(long)poses.Length * framesPerPose} frames";
            }
        }

        private static string PosesFromText(string text)
        {
            string vowels = "aeiou";
            var poses = new StringBuilder();

            foreach (Match token in Regex.Matches(text.ToLowerInvariant(), @"[a-z]+(?:['’][a-z]+)*|[,.!?;:]+"))
            {
                string word = token.Value;
                if (!char.IsLetter(word[0]))
                {
                    poses.Append(word.Any(c => ".!?".Contains(c)) ? ".." : ".");
                    continue;
                }

                if (word is "i" or "you")
                {
                    poses.Append(word == "i" ? 'a' : 'u');
                    continue;
                }

                if (word.Length > 2 && word.EndsWith('e') && !vowels.Contains(word[^2]) && word[..^1].Any(c => vowels.Contains(c)))
                {
                    word = word[..^1];
                }

                foreach (Match vowel in Regex.Matches(word, "[aeiou]+y?|y$"))
                {
                    char pose = vowel.Value switch
                    {
                        "ee" or "ea" or "y" => 'i',
                        "oo" => 'u',
                        "ai" or "ay" => 'e',
                        _ => vowel.Value[0]
                    };
                    poses.Append(pose);
                }
            }

            string sequence = poses.ToString().Trim('.');

            return sequence.Length == 0 ? "" : sequence + "..";
        }

        private static void DrawJumpToPage(TreeNodeMsgProperty node, MsgPropJumpToPage jump)
        {
            byte endGroup = 0xFE;
            byte continueSequentially = 0xFF;

            PropertyEditorBuilder.CreateHeader("Jump to Page");
            PropertyEditorBuilder.CreateInput("Trigger Frame", jump.TriggerFrame.ToString(), value => jump.TriggerFrame = ushort.Parse(value), NumberBox.NumberMode.Ushort);
            PropertyEditorBuilder.CreateInput("Flags", jump.Flags.ToString(), value => jump.Flags = byte.Parse(value), NumberBox.NumberMode.Byte);

            var pages = ((TreeNodeMsgGroup)node.Parent.Parent).Nodes.Cast<TreeNodeMsgEvent>().Take(endGroup).ToList();
            var destinations = pages.Select(page => $"{page.Index}: {page.Text}").ToList();
            int endGroupOption = destinations.Count;
            destinations.Add("End Group");
            int sequentialOption = destinations.Count;
            destinations.Add("Continue Sequentially");

            int selected = sequentialOption;
            if (jump.TargetPage != null)
            {
                int pageIndex = pages.FindIndex(page => page.Event == jump.TargetPage);
                if (pageIndex >= 0)
                {
                    selected = pageIndex;
                }
            }
            else if (jump.TargetPageIndex == endGroup)
            {
                selected = endGroupOption;
            }
            else if (jump.TargetPageIndex < endGroup)
            {
                selected = destinations.Count;
                destinations.Add($"Unresolved Page {jump.TargetPageIndex}");
            }

            PropertyEditorBuilder.CreateComboBox("Destination", selected, destinations.ToArray(), SetDestination);

            void SetDestination(int index)
            {
                if (index >= 0 && index < pages.Count)
                {
                    jump.TargetPage = pages[index].Event;
                    jump.TargetPageIndex = (byte)index;
                }
                else if (index == endGroupOption || index == sequentialOption)
                {
                    jump.TargetPage = null;
                    jump.TargetPageIndex = index == endGroupOption ? endGroup : continueSequentially;
                }
            }
        }

        public static void DrawProperty(Form1 form, TreeNodeMsgProperty prt)
        {

            if (prt.Property is MsgPropMoveToEntityY0 movement)
            {
                DrawMovement(form, prt, movement);
                return;
            }

            PropertyEditorBuilder.CreateHeader("Property");
            PropertyEditorBuilder.CreateInput("Type", ((ushort)prt.Property.PropType).ToString("X"), val => prt.Property.PropType = ushort.Parse(val, NumberStyles.HexNumber));

            bool isY0 = Form1.curGame >= HActLib.Game.Ishin;
            var propEnumType = isY0 ? typeof(MsgPropTypeY0) : typeof(MsgPropTypeY5);
            string name = Enum.GetName(propEnumType, (ushort)prt.Property.PropType);

            switch (name)
            {
                case "DialogueSettings":
                    DrawDialogueSettings(form, prt.Property as MsgPropDialogueSettings);
                    break;

                case "PropertyDelay" when prt.Property is MsgPropPropertyDelay delay:
                    PropertyEditorBuilder.CreateHeader("Property Delay");
                    PropertyEditorBuilder.CreateInput("Delay (seconds)", delay.DurationSeconds.ToString("R", CultureInfo.InvariantCulture), value => delay.DurationSeconds = Utils.InvariantParse(value), NumberBox.NumberMode.Float);
                    break;
                case "MoveSpeedOverride" when prt.Property is MsgPropMoveSpeedOverride speed:
                    DrawMovementSpeed(speed);
                    break;

                case "JumpToPage" when prt.Property is MsgPropJumpToPage jump:
                    DrawJumpToPage(prt, jump);
                    break;

                case "ScenarioBranching" when prt.Property is MsgPropScenarioBranching scenario:
                    PropertyEditorBuilder.CreateHeader("Scenario Branching");
                    PropertyEditorBuilder.CreateInput("Unk1", scenario.Unk1.ToString(), val => scenario.Unk1 = byte.Parse(val));
                    PropertyEditorBuilder.CreateInput("Unk2", scenario.Unk2.ToString(), val => scenario.Unk2 = byte.Parse(val));
                    DrawBranchingEvent(prt, scenario.BranchingEvent, target => scenario.BranchingEvent = target);
                    break;

                case "ChoiceBranching":
                case "ChoiceBranching2":
                case "UnknownBranching":
                    DrawChoiceBranching(prt, prt.Property as MsgPropBranching);
                    break;

                case "SetSpeaker" when prt.Property is MsgPropSetSpeaker setSpeaker:
                    PropertyEditorBuilder.CreateHeader("Set Speaker");
                    PropertyEditorBuilder.CreateInput("Speaker Name", setSpeaker.SpeakerName, val => setSpeaker.SpeakerName = val);
                    PropertyEditorBuilder.CreateInput("Entity UID", setSpeaker.EntityUID.ToString(), val => setSpeaker.EntityUID = int.Parse(val), NumberBox.NumberMode.Int);
                    break;

                case "SpeechPause":
                    DrawSpeechPause((TreeNodeMsgEvent)prt.Parent, prt.Property as MsgPropSpeechPause);
                    break;

                case "PlayAnimation":
                case "PlayAnimationRelated":
                    DrawPlayAnimation(prt.Property as MsgPropPlayAnimation);
                    break;

                case "PlayAnimationLoop" when prt.Property is MsgPropPlayAnimationLoop loopAnim:
                    PropertyEditorBuilder.CreateHeader("Play Looping Animation");

                    PropertyEditorBuilder.CreateInput("Animation", loopAnim.Animation1.ToString(), val => loopAnim.Animation1 = val);
                    PropertyEditorBuilder.CreateInput("Entity UID", loopAnim.EntityUID.ToString(), val => loopAnim.EntityUID = int.Parse(val), NumberBox.NumberMode.Int);
                    break;

                case "SetIdleAnimation" when prt.Property is MsgPropSetIdleAnimation setIdleAnim:
                    PropertyEditorBuilder.CreateHeader("Set Idle Animation");

                    PropertyEditorBuilder.CreateInput("Animation", setIdleAnim.Animation1.ToString(), val => setIdleAnim.Animation1 = val);
                    PropertyEditorBuilder.CreateInput("Entity UID", setIdleAnim.EntityUID.ToString(), val => setIdleAnim.EntityUID = int.Parse(val), NumberBox.NumberMode.Int);
                    break;

                case "PlayActionSetAnimation" when prt.Property is MsgPropPlayActionSetAnimation casAnim:
                    PropertyEditorBuilder.CreateHeader("Play Actionset Animation");

                    PropertyEditorBuilder.CreateInput("Animation", casAnim.Animation1.ToString(), val => casAnim.Animation1 = val);
                    PropertyEditorBuilder.CreateInput("Unknown", casAnim.Unk1.ToString(), val => casAnim.Unk1 = byte.Parse(val), NumberBox.NumberMode.Byte);
                    PropertyEditorBuilder.CreateInput("Talk Animation", casAnim.TalkSound.ToString(), val => casAnim.TalkSound = short.Parse(val), NumberBox.NumberMode.Short);
                    PropertyEditorBuilder.CreateInput("Unknown", casAnim.Unk3.ToString(), val => casAnim.Unk3 = byte.Parse(val), NumberBox.NumberMode.Byte);
                    PropertyEditorBuilder.CreateInput("Unknown", casAnim.Unk4.ToString(), val => casAnim.Unk4 = short.Parse(val), NumberBox.NumberMode.Short);
                    PropertyEditorBuilder.CreateInput("Entity UID", casAnim.EntityUID.ToString(), val => casAnim.EntityUID = int.Parse(val), NumberBox.NumberMode.Int);
                    break;

                case "Reactor" when prt.Property is MsgPropReactor reactor:
                    PropertyEditorBuilder.CreateHeader("Reactor");

                    PropertyEditorBuilder.CreateInput("Animation", reactor.Reactor, val => reactor.Reactor = val);
                    PropertyEditorBuilder.CreateInput("Entity UID", reactor.EntityUID.ToString(), val => reactor.EntityUID = int.Parse(val), NumberBox.NumberMode.Int);
                    PropertyEditorBuilder.CreateInput("Unknown", reactor.Unk1.ToString(), val => reactor.Unk1 = ushort.Parse(val), NumberBox.NumberMode.Ushort);
                    PropertyEditorBuilder.CreateInput("Unknown", reactor.Unk2.ToString(), val => reactor.Unk2 = int.Parse(val), NumberBox.NumberMode.Int);
                    PropertyEditorBuilder.CreateInput("Unknown", reactor.Unk3.ToString(), val => reactor.Unk3 = ushort.Parse(val), NumberBox.NumberMode.Ushort);
                    break;

                case "Choice" when prt.Property is MsgPropChoice choice:
                    PropertyEditorBuilder.CreateHeader("Choice");

                    PropertyEditorBuilder.CreateInput("Choice", choice.Choice, val => choice.Choice = val);
                    PropertyEditorBuilder.CreateInput("Unknown", choice.Unk1.ToString(), val => choice.Unk1 = ushort.Parse(val), NumberBox.NumberMode.Ushort);
                    PropertyEditorBuilder.CreateInput("Unknown", choice.Unk2.ToString(), val => choice.Unk2 = int.Parse(val), NumberBox.NumberMode.Int);
                    PropertyEditorBuilder.CreateInput("Unknown", choice.Unk3.ToString(), val => choice.Unk3 = short.Parse(val), NumberBox.NumberMode.Short);
                    PropertyEditorBuilder.CreateInput("Unknown", choice.Unk4.ToString(), val => choice.Unk4 = int.Parse(val), NumberBox.NumberMode.Int);
                    break;

                case "MoveToEntity" when prt.Property is MsgPropMoveToEntity move:
                    PropertyEditorBuilder.CreateHeader("Move");

                    PropertyEditorBuilder.CreateInput("Entity UID To Walk To", move.EntityToWalkTo.ToString("x"), val => move.EntityToWalkTo = int.Parse(val, NumberStyles.HexNumber), NumberBox.NumberMode.Int, hex: true);
                    PropertyEditorBuilder.CreateInput("Entity UID", move.EntityUID.ToString("x"), val => move.EntityUID = int.Parse(val, NumberStyles.HexNumber), NumberBox.NumberMode.Int, hex: true);
                    break;

                case "TeleportToEntity" when prt.Property is MsgPropTeleportToEntity teleport:
                    PropertyEditorBuilder.CreateHeader("Teleport");

                    PropertyEditorBuilder.CreateInput("Entity UID To Teleport To", teleport.EntityUIDToTeleportTo.ToString("x"), val => teleport.EntityUIDToTeleportTo = int.Parse(val, NumberStyles.HexNumber), NumberBox.NumberMode.Int, hex: true);
                    PropertyEditorBuilder.CreateInput("Entity UID", teleport.EntityUID.ToString("x"), val => teleport.EntityUID = int.Parse(val, NumberStyles.HexNumber), NumberBox.NumberMode.Int, hex: true);
                    break;

                case "TeleportToMsgCoordinate" when prt.Property is MsgPropTeleportToCoordinate teleportToCoord:
                    PropertyEditorBuilder.CreateHeader("Teleport (MSG Coordinate)");
                    PropertyEditorBuilder.CreateInput("Unknown 1", teleportToCoord.Unk1.ToString(), val => teleportToCoord.Unk1 = int.Parse(val), NumberBox.NumberMode.Int);
                    PropertyEditorBuilder.CreateInput("Unknown 2", teleportToCoord.Unk2.ToString(), val => teleportToCoord.Unk2 = short.Parse(val), NumberBox.NumberMode.Short);
                    PropertyEditorBuilder.CreateInput("Coordinate ID", teleportToCoord.CoordinateID.ToString(), val => teleportToCoord.CoordinateID = int.Parse(val));
                    PropertyEditorBuilder.CreateInput("Entity UID", teleportToCoord.EntityUID.ToString(), val => teleportToCoord.EntityUID = int.Parse(val));
                    break;

                case "FaceEntity" when prt.Property is MsgPropFaceEntity faceEntity:
                    DrawFaceEntity(faceEntity, isY0);
                    break;

                case "FaceExpression" when prt.Property is MsgPropFaceExpression faceExp:
                    PropertyEditorBuilder.CreateHeader("Face Expression");

                    PropertyEditorBuilder.CreateInput("IFA ID", faceExp.IfaID.ToString(), val => faceExp.IfaID = short.Parse(val), NumberBox.NumberMode.Ushort);
                    PropertyEditorBuilder.CreateInput("IFA ID 2", faceExp.IfaID2.ToString(), val => faceExp.IfaID2 = short.Parse(val), NumberBox.NumberMode.Ushort);

                    PropertyEditorBuilder.CreateInput("Unknown 1", faceExp.Unk1.ToString(), val => faceExp.Unk1 = int.Parse(val), NumberBox.NumberMode.Int);
                    PropertyEditorBuilder.CreateInput("Unknown 2", faceExp.Unk2.ToString(), val => faceExp.Unk2 = short.Parse(val), NumberBox.NumberMode.Short);

                    PropertyEditorBuilder.CreateInput("Entity UID", faceExp.EntityUID.ToString(), val => faceExp.EntityUID = int.Parse(val), NumberBox.NumberMode.Int);
                    break;

                case "CameraParam" when isY0 && prt.Property is MsgPropCameraParam camera:
                    DrawCameraParam(form, prt, camera);
                    break;

                case "CameraParam":
                    DrawLegacyCameraParam(form, prt.Property as MsgPropCameraParam);
                    break;

                case "SetWindowType" when prt.Property is MsgPropSetWindowType setWindowType:
                    PropertyEditorBuilder.CreateHeader("Set Talk Window Type");

                    PropertyEditorBuilder.CreateInput("Window Type", setWindowType.WindowType.ToString(), val => setWindowType.WindowType = ushort.Parse(val), NumberBox.NumberMode.Ushort);
                    break;

                case "ScreenFadeIn" when prt.Property is MsgPropScreenFadeIn fadeIn:
                    PropertyEditorBuilder.CreateHeader("Screen Fade In");

                    PropertyEditorBuilder.CreateInput("Time (Frames)", fadeIn.Time.ToString(CultureInfo.InvariantCulture), val => fadeIn.Time = Utils.InvariantParse(val), NumberBox.NumberMode.Float);
                    break;

                case "ScreenFadeOut" when prt.Property is MsgPropScreenFadeOut fadeOut:
                    PropertyEditorBuilder.CreateHeader("Screen Fade Out");

                    PropertyEditorBuilder.CreateInput("Time (Frames)", fadeOut.Time.ToString(CultureInfo.InvariantCulture), val => fadeOut.Time = Utils.InvariantParse(val), NumberBox.NumberMode.Float);
                    break;

                case "SetVisibility" when prt.Property is MsgPropSetVisibility setInvis:
                    PropertyEditorBuilder.CreateHeader("Set Invisible");

                    PropertyEditorBuilder.CreateInput("Visible", setInvis.Invisible.ToString(), val => setInvis.Invisible = ushort.Parse(val), NumberBox.NumberMode.Ushort);
                    PropertyEditorBuilder.CreateInput("Entity UID", setInvis.EntityUID.ToString(), val => setInvis.EntityUID = int.Parse(val), NumberBox.NumberMode.Int);
                    break;

                case "PlayBgm" when prt.Property is MsgPropPlayBGM playBgm:
                    PropertyEditorBuilder.CreateHeader("Play BGM");

                    PropertyEditorBuilder.CreateInput("BGM", playBgm.BGM, val => playBgm.BGM = val);
                    PropertyEditorBuilder.CreateInput("Unknown 1", playBgm.Unk1.ToString(), val => playBgm.Unk1 = int.Parse(val), NumberBox.NumberMode.Int);
                    PropertyEditorBuilder.CreateInput("Unknown 2", playBgm.Unk2.ToString(), val => playBgm.Unk2 = int.Parse(val), NumberBox.NumberMode.Int);
                    PropertyEditorBuilder.CreateInput("Unknown 3", playBgm.Unk3.ToString(CultureInfo.InvariantCulture), val => playBgm.Unk3 = Utils.InvariantParse(val), NumberBox.NumberMode.Float);
                    break;

                case "CharacterSpeech" when prt.Property is MsgPropCharacterSpeech charaSpeech:
                    PropertyEditorBuilder.CreateHeader("Character Speech");

                    PropertyEditorBuilder.CreateInput("Unknown", charaSpeech.Unknown.ToString(), val => charaSpeech.Unknown = int.Parse(val));
                    PropertyEditorBuilder.CreateInput("Unknown", charaSpeech.Unknown2.ToString(), val => charaSpeech.Unknown2 = short.Parse(val));
                    PropertyEditorBuilder.CreateInput("Speech", charaSpeech.Speech, val => charaSpeech.Speech = val);
                    PropertyEditorBuilder.CreateInput("Entity UID", charaSpeech.EntityUID.ToString(), val => charaSpeech.EntityUID = int.Parse(val), NumberBox.NumberMode.Int);
                    break;

                case "TalkVoice" when prt.Property is MsgPropTalkVoice talkVoice:
                    PropertyEditorBuilder.CreateHeader("Talk Voice");
                    PropertyEditorBuilder.CreateInput("Voice Index", talkVoice.VoiceIndex.ToString(), value => talkVoice.VoiceIndex = byte.Parse(value), NumberBox.NumberMode.Byte);
                    PropertyEditorBuilder.CreateInput("Frame", talkVoice.Frame.ToString(), value => talkVoice.Frame = ushort.Parse(value), NumberBox.NumberMode.Ushort);
                    PropertyEditorBuilder.CreateInput("Speaker UID", talkVoice.SpeakerUID.ToString(), value => talkVoice.SpeakerUID = int.Parse(value), NumberBox.NumberMode.Int);
                    break;

                case "PlayDialogueSound" when prt.Property is MsgPropPlayDialogueSound dialogueSound:
                    DrawDialogueSound(dialogueSound);
                    break;

                case "SpecialCommand" when prt.Property is MsgPropSpecialCommand unkPropStr1:
                    PropertyEditorBuilder.CreateHeader("Special Command");

                    PropertyEditorBuilder.CreateInput("Flags", unkPropStr1.Flags.ToString(), val => unkPropStr1.Flags = byte.Parse(val), NumberBox.NumberMode.Byte);
                    PropertyEditorBuilder.CreateInput("Command Group", unkPropStr1.CommandGroup.ToString(), val => unkPropStr1.CommandGroup = byte.Parse(val), NumberBox.NumberMode.Byte);
                    PropertyEditorBuilder.CreateInput("Command", unkPropStr1.Command.ToString(), val => unkPropStr1.Command = byte.Parse(val), NumberBox.NumberMode.Byte);
                    PropertyEditorBuilder.CreateInput("Argument", unkPropStr1.Argument.ToString(), val => unkPropStr1.Argument = byte.Parse(val), NumberBox.NumberMode.Byte);
                    PropertyEditorBuilder.CreateInput("Frame", unkPropStr1.TriggerFrame.ToString(), val => unkPropStr1.TriggerFrame = ushort.Parse(val), NumberBox.NumberMode.Ushort);
                    PropertyEditorBuilder.CreateInput("Extra Argument", unkPropStr1.ExtraArgument.ToString(), val => unkPropStr1.ExtraArgument = ushort.Parse(val), NumberBox.NumberMode.Ushort);
                    PropertyEditorBuilder.CreateInput("String Argument", unkPropStr1.StringArgument.ToString(), val => unkPropStr1.StringArgument = val);
                    break;

                case "UnknownPropWithString2" when prt.Property is MsgPropUnknownPropWString2 unkPropStr2:
                    PropertyEditorBuilder.CreateHeader("Unknown Prop");

                    PropertyEditorBuilder.CreateInput("Unknown 1", unkPropStr2.Unk1.ToString(), val => unkPropStr2.Unk1 = ushort.Parse(val), NumberBox.NumberMode.Ushort);
                    PropertyEditorBuilder.CreateInput("Unknown 2", unkPropStr2.Unk2.ToString(), val => unkPropStr2.Unk2 = int.Parse(val), NumberBox.NumberMode.Int);

                    PropertyEditorBuilder.CreateInput("Unknown String", unkPropStr2.UnknownString.ToString(), val => unkPropStr2.UnknownString = val);
                    break;

                case "PlayHAct" when prt.Property is MsgPropPlayHAct playHAct:
                    PropertyEditorBuilder.CreateHeader("Play HAct");

                    PropertyEditorBuilder.CreateInput("HAct", playHAct.HAct, val => playHAct.HAct = val);
                    PropertyEditorBuilder.CreateInput("Unknown 1", playHAct.Unk1.ToString(), val => playHAct.Unk1 = short.Parse(val), NumberBox.NumberMode.Short);
                    PropertyEditorBuilder.CreateInput("Unknown 2", playHAct.Unk2.ToString(), val => playHAct.Unk2 = short.Parse(val), NumberBox.NumberMode.Int);
                    PropertyEditorBuilder.CreateInput("Unknown 3", playHAct.Unk3.ToString(), val => playHAct.Unk3 = short.Parse(val), NumberBox.NumberMode.Short);
                    break;

            }
        }

        private static void DrawDialogueSettings(Form1 form, MsgPropDialogueSettings settings)
        {
            PropertyEditorBuilder.CreateHeader("Dialogue Settings");
            PropertyEditorBuilder.CreateInput("Unk1", settings.Unk1.ToString(), value => settings.Unk1 = short.Parse(value));
            PropertyEditorBuilder.CreateInput("Unk2", settings.Unk2.ToString(), value => settings.Unk2 = short.Parse(value));
            PropertyEditorBuilder.CreateInput("Unk3", settings.Unk3.ToString(), value => settings.Unk3 = short.Parse(value));
            PropertyEditorBuilder.CreateInput("Duration", settings.Duration.ToString(), value => settings.Duration = short.Parse(value));
            var lengthBox = PropertyEditorBuilder.CreateInput("Text Length", settings.TextLength.ToString(), value => settings.TextLength = short.Parse(value), NumberBox.NumberMode.Short);
            PropertyEditorBuilder.CreateInput("Entity UID", settings.EntityUID.ToString(), value => settings.EntityUID = int.Parse(value), NumberBox.NumberMode.Int);
            PropertyEditorBuilder.CreateButton("Set length to text length", SetLengthToTextLength);

            void SetLengthToTextLength()
            {
                string text = ((TreeNodeMsgEvent)form.nodesTree.SelectedNode.Parent).Event.Value;
                int length = text?.Length ?? 0;

                lengthBox.Text = length.ToString();
                settings.TextLength = (short)length;
            }
        }

        private static void DrawChoiceBranching(TreeNodeMsgProperty node, MsgPropBranching branch)
        {
            PropertyEditorBuilder.CreateHeader("Choice Branching");
            PropertyEditorBuilder.CreateInput("Unk1", branch.Unk1.ToString(), value => branch.Unk1 = byte.Parse(value));
            DrawBranchingEvent(node, branch.BranchingEvent, target => branch.BranchingEvent = target);
        }

        private static void DrawBranchingEvent(TreeNodeMsgProperty node, MsgEvent target, Action<MsgEvent> setTarget)
        {
            var group = (TreeNodeMsgGroup)node.Parent.Parent;
            var pages = group.Nodes.Cast<TreeNodeMsgEvent>().ToList();
            int selectedPage = pages.FindIndex(page => page.Event == target);

            PropertyEditorBuilder.CreateComboBox("Branching Event", selectedPage, pages.Select(page => page.Text).ToArray(), index => setTarget(pages[index].Event));
        }

        private static void DrawSpeechPause(TreeNodeMsgEvent page, MsgPropSpeechPause pause)
        {
            PropertyEditorBuilder.CreateHeader("Speech Pause");
            PropertyEditorBuilder.CreateInput("Pause Length", pause.PauseLength.ToString(), value => pause.PauseLength = ushort.Parse(value), NumberBox.NumberMode.Ushort);
            var positionBox = PropertyEditorBuilder.CreateInput("Pause Position", pause.PausePosition.ToString(), value => pause.PausePosition = ushort.Parse(value), NumberBox.NumberMode.Ushort);

            string text = page.Event.Value;
            string marker = "<--(PAUSE)";
            string markedText = pause.PausePosition >= text.Length ? text + marker : text.Insert(pause.PausePosition, marker);
            PropertyEditorBuilder.CreateMultilineInput("Pause", markedText, SetMarkedPosition, 40);

            void SetMarkedPosition(string value)
            {
                int position = value.IndexOf(marker);
                if (position < 0)
                {
                    return;
                }

                positionBox.Text = position.ToString();
                pause.PausePosition = (ushort)position;
            }
        }

        private static void DrawPlayAnimation(MsgPropPlayAnimation animation)
        {
            PropertyEditorBuilder.CreateHeader("Play Animation");
            PropertyEditorBuilder.CreateInput("Animation", animation.Animation1.ToString(), value => animation.Animation1 = value);
            PropertyEditorBuilder.CreateInput("Entity UID", animation.EntityUID.ToString(), value => animation.EntityUID = int.Parse(value), NumberBox.NumberMode.Int);
        }

        private static void DrawDialogueSound(MsgPropPlayDialogueSound sound)
        {
            PropertyEditorBuilder.CreateHeader("Dialogue Sound");
            PropertyEditorBuilder.CreateInput("Cuesheet ID", sound.CuesheetID.ToString("X4"), value => sound.CuesheetID = ushort.Parse(value, NumberStyles.HexNumber), NumberBox.NumberMode.Ushort, hex: true);
            PropertyEditorBuilder.CreateInput("Cue ID", sound.CueID.ToString(), value => sound.CueID = ushort.Parse(value), NumberBox.NumberMode.Ushort);
            PropertyEditorBuilder.CreateInput("Speaker UID", sound.SpeakerUID.ToString("X8"), value => sound.SpeakerUID = int.Parse(value, NumberStyles.HexNumber), NumberBox.NumberMode.Int, hex: true);

            var speechName = PropertyEditorBuilder.CreateInput("Speech Name", sound.SpeechName ?? string.Empty, null);
            speechName.TextChanged += (_, _) => sound.SpeechName = speechName.Text;
            PropertyEditorBuilder.CreateInput("Flags", sound.Flags.ToString(), value => sound.Flags = byte.Parse(value), NumberBox.NumberMode.Byte);
            PropertyEditorBuilder.CreateInput("Unknown 2", sound.Unk2.ToString(), value => sound.Unk2 = byte.Parse(value), NumberBox.NumberMode.Byte);
            PropertyEditorBuilder.CreateInput("Unknown 3", sound.unk3.ToString(), value => sound.unk3 = ushort.Parse(value), NumberBox.NumberMode.Ushort);
        }

        private static void DrawLegacyCameraParam(Form1 form, MsgPropCameraParam camera)
        {
            PropertyEditorBuilder.CreateHeader("Camera Param");
            PropertyEditorBuilder.CreateInput("Flags", camera.Flags1.ToString(), value => camera.Flags1 = (MsgPropCameraParam.Flag1)ushort.Parse(value), NumberBox.NumberMode.Ushort);
            PropertyEditorBuilder.CreateInput("Flags", camera.Flags2.ToString(), value => camera.Flags2 = ushort.Parse(value), NumberBox.NumberMode.Ushort);
            PropertyEditorBuilder.CreateInput("Unknown", camera.Unk1.ToString(), value => camera.Unk1 = ushort.Parse(value), NumberBox.NumberMode.Ushort);

            if (((ushort)camera.Flags1 & 49152) != 0)
            {
                bool useEntityUids = (camera.Flags2 & 25600) != 0;
                PropertyEditorBuilder.CreateInput(useEntityUids ? "Entity UID 1" : "Integer Value 1", camera.IntVal1.ToString(), value => camera.IntVal1 = int.Parse(value), NumberBox.NumberMode.Int);
                PropertyEditorBuilder.CreateInput(useEntityUids ? "Entity UID 2" : "Integer Value 2", camera.IntVal2.ToString(), value => camera.IntVal2 = int.Parse(value), NumberBox.NumberMode.Int);
            }
            else if (camera.Flags1.HasFlag(MsgPropCameraParam.Flag1.MoveCameraInterpolated) || camera.Flags1.HasFlag(MsgPropCameraParam.Flag1.MoveCamera))
            {
                PropertyEditorBuilder.CreateInput("Lookat Coordinate ID", camera.IntVal1.ToString(), value => camera.IntVal1 = ushort.Parse(value), NumberBox.NumberMode.Ushort);
                PropertyEditorBuilder.CreateInput("Position Coordinate ID", camera.IntVal2.ToString(), value => camera.IntVal2 = ushort.Parse(value), NumberBox.NumberMode.Ushort);

                var position = (TreeNodeMsgCoordinate)form.nodesTree.Nodes[1].Nodes[camera.IntVal2];
                var lookAt = (TreeNodeMsgCoordinate)form.nodesTree.Nodes[1].Nodes[camera.IntVal1];

                DrawLegacyCameraCoordinate(position, "Position");
                PropertyEditorBuilder.CreateSpace(10);
                DrawLegacyCameraCoordinate(lookAt, "Lookat");
            }
            else
            {
                PropertyEditorBuilder.CreateInput("UShort Value 1", camera.IntVal1.ToString(), value => camera.IntVal1 = ushort.Parse(value), NumberBox.NumberMode.Ushort);
                PropertyEditorBuilder.CreateInput("UShort Value 2", camera.IntVal2.ToString(), value => camera.IntVal2 = ushort.Parse(value), NumberBox.NumberMode.Ushort);
            }

            if (camera.Flags1.HasFlag(MsgPropCameraParam.Flag1.MoveCameraInterpolated))
            {
                PropertyEditorBuilder.CreateInput("Interpolation Duration", camera.FloatVal1.ToString(CultureInfo.InvariantCulture), value => camera.FloatVal1 = Utils.InvariantParse(value), NumberBox.NumberMode.Float);
            }
        }

        private static void DrawLegacyCameraCoordinate(TreeNodeMsgCoordinate node, string label)
        {
            MsgPositionData position = node.Position;

            PropertyEditorBuilder.CreateInput($"{label} X", position.Position.x.ToString(CultureInfo.InvariantCulture), SetX, NumberBox.NumberMode.Float);
            PropertyEditorBuilder.CreateInput($"{label} Y", position.Position.y.ToString(CultureInfo.InvariantCulture), SetY, NumberBox.NumberMode.Float);
            PropertyEditorBuilder.CreateInput($"{label} Z", position.Position.z.ToString(CultureInfo.InvariantCulture), SetZ, NumberBox.NumberMode.Float);

            void SetX(string value)
            {
                position.Position.x = Utils.InvariantParse(value);
                node.Position = position;
            }

            void SetY(string value)
            {
                position.Position.y = Utils.InvariantParse(value);
                node.Position = position;
            }

            void SetZ(string value)
            {
                position.Position.z = Utils.InvariantParse(value);
                node.Position = position;
            }
        }

        private static void DrawFaceEntity(MsgPropFaceEntity faceEntity, bool isY0)
        {
            PropertyEditorBuilder.CreateHeader("Face Entity");

            CreatePropertySelector("Facing Mode", (int)faceEntity.Mode, new[] { "Automatic", "Turn body", "Head and eyes", "Eyes only", "Clear tracking" }, index => faceEntity.Mode = (MsgPropFaceEntity.FacingMode)index);
            CreatePropertySelector("Head-aim response", (int)faceEntity.HeadAim, new[] { "Normal (1×)", "Fast (4×)", "Faster (8×)", "Snap" }, index => faceEntity.HeadAim = (MsgPropFaceEntity.HeadAimResponse)index);

            PropertyEditorBuilder.CreateInput("Frame", faceEntity.Frame.ToString(), value => faceEntity.Frame = ushort.Parse(value), NumberBox.NumberMode.Ushort);
            PropertyEditorBuilder.CreateInput("Entity UID", faceEntity.EntityUID.ToString("X"), value => faceEntity.EntityUID = int.Parse(value, NumberStyles.HexNumber), NumberBox.NumberMode.Int, hex: true);
            PropertyEditorBuilder.CreateInput("Target UID", faceEntity.TargetUID.ToString("X"), value => faceEntity.TargetUID = int.Parse(value, NumberStyles.HexNumber), NumberBox.NumberMode.Int, hex: true);
            PropertyEditorBuilder.CreateInput("Flags", faceEntity.Flags.ToString(), value => faceEntity.Flags = byte.Parse(value), NumberBox.NumberMode.Byte);
            PropertyEditorBuilder.CreateInput("Unk1", faceEntity.Unk1.ToString(), value => faceEntity.Unk1 = ushort.Parse(value), NumberBox.NumberMode.Ushort);
        }

        private static void CreatePropertySelector(string label, int value, string[] options, Action<int> editedCallback)
        {
            int knownOptionCount = options.Length;
            if (value >= knownOptionCount)
            {
                options = options.Append($"Unknown ({value})").ToArray();
                value = knownOptionCount;
            }

            PropertyEditorBuilder.CreateComboBox(label, value, options, SelectOption);

            void SelectOption(int index)
            {
                if (index >= 0 && index < knownOptionCount)
                {
                    editedCallback(index);
                }
            }
        }

        private static void DrawCameraParam(Form1 form, TreeNodeMsgProperty node, MsgPropCameraParam camera)
        {
            if (camera.IsPart)
            {
                DrawCameraCompanion(camera);
                return;
            }

            string[] modes = { "No move", "Linear", "Quadratic ease-in", "Quadratic ease-out", "Cosine ease-in/out" };
            TextBox durationInput = null;

            PropertyEditorBuilder.CreateHeader("Camera Shot");
            CreatePropertySelector("Easing", (int)camera.Mode, modes, SetMode);
            durationInput = PropertyEditorBuilder.CreateInput("Duration (seconds)", camera.DurationSeconds.ToString("R", CultureInfo.InvariantCulture), value => camera.DurationSeconds = Utils.InvariantParse(value), NumberBox.NumberMode.Float, readOnly: camera.Mode == MsgPropCameraParam.CameraMoveMode.NoMove);
            PropertyEditorBuilder.CreateInput("Trigger frame", camera.TriggerFrame.ToString(), SetTriggerFrame, NumberBox.NumberMode.Ushort);
            PropertyEditorBuilder.CreateInput("Side adjustment (0 = off)", camera.CameraSideAdjustment.ToString(), value => camera.CameraSideAdjustment = byte.Parse(value), NumberBox.NumberMode.Byte);

            DrawShotCoordinate(form, "Position", camera.PositionCoordinateIndex, value => camera.PositionCoordinateIndex = value);
            DrawShotCoordinate(form, "Look-at", camera.LookAtCoordinateIndex, value => camera.LookAtCoordinateIndex = value, showFieldOfView: true);

            void SetMode(int index)
            {
                camera.Mode = (MsgPropCameraParam.CameraMoveMode)index;
                if (durationInput != null)
                {
                    durationInput.ReadOnly = camera.Mode == MsgPropCameraParam.CameraMoveMode.NoMove;
                }
            }

            void SetTriggerFrame(string value)
            {
                ushort frame = ushort.Parse(value);
                if (node.NextNode is TreeNodeMsgProperty next && next.Property is MsgPropCameraParam companion && companion.PropType == camera.PropType && companion.IsPart && companion.TriggerFrame == camera.TriggerFrame)
                {
                    companion.TriggerFrame = frame;
                }

                camera.TriggerFrame = frame;
            }
        }

        private static void DrawCameraCompanion(MsgPropCameraParam camera)
        {
            PropertyEditorBuilder.CreateHeader("Camera Companion");
            var effectiveClip = PropertyEditorBuilder.CreateInput("Near clip distance", camera.NearClipDistance.ToString("0.###", CultureInfo.InvariantCulture), null, readOnly: true);
            PropertyEditorBuilder.CreateInput("Near clip (thousandths)", camera.NearClipThousandths.ToString(), SetNearClip, NumberBox.NumberMode.Ushort);
            PropertyEditorBuilder.CreateInput("Position anchor UID (2 = world)", camera.PositionAnchorUid.ToString(), value => camera.PositionAnchorUid = uint.Parse(value), NumberBox.NumberMode.UInt);
            PropertyEditorBuilder.CreateInput("Look-at anchor UID (2 = world)", camera.LookAtAnchorUid.ToString(), value => camera.LookAtAnchorUid = uint.Parse(value), NumberBox.NumberMode.UInt);

            void SetNearClip(string value)
            {
                camera.NearClipThousandths = ushort.Parse(value);
                effectiveClip.Text = camera.NearClipDistance.ToString("0.###", CultureInfo.InvariantCulture);
            }
        }

        private static void DrawShotCoordinate(Form1 form, string label, ushort index, Action<ushort> setIndex, bool showFieldOfView = false)
        {
            var coordinates = form.nodesTree.Nodes.Count > 1 ? form.nodesTree.Nodes[1].Nodes : null;
            TreeNodeMsgCoordinate coordinate = null;
            Action<ushort> refreshCoordinate = null;
            Action refreshFieldOfView = null;

            PropertyEditorBuilder.CreateSpace(10);
            PropertyEditorBuilder.CreateInput($"{label} coordinate ID", index.ToString(), SelectCoordinate, NumberBox.NumberMode.Ushort);
            var x = PropertyEditorBuilder.CreateInput($"{label} X", "", SetX, NumberBox.NumberMode.Float);
            var y = PropertyEditorBuilder.CreateInput($"{label} Y", "", SetY, NumberBox.NumberMode.Float);
            var z = PropertyEditorBuilder.CreateInput($"{label} Z", "", SetZ, NumberBox.NumberMode.Float);

            if (showFieldOfView)
            {
                double angleUnitsPerTurn = 65536.0;
                double degreesPerAngleUnit = 360.0 / angleUnitsPerTurn;
                double radiansPerAngleUnit = (2.0 * Math.PI) / angleUnitsPerTurn;

                var degrees = PropertyEditorBuilder.CreateInput("Field of view (degrees, 0 = keep)", "", value => SetFieldOfView(value, degreesPerAngleUnit), NumberBox.NumberMode.Float);
                var radians = PropertyEditorBuilder.CreateInput("Field of view (radians, 0 = keep)", "", value => SetFieldOfView(value, radiansPerAngleUnit), NumberBox.NumberMode.Float);
                var yaw = PropertyEditorBuilder.CreateInput("Yaw (raw)", "", value => SetYaw(int.Parse(value, NumberStyles.Number, CultureInfo.CurrentCulture)), NumberBox.NumberMode.Int);
                refreshFieldOfView = RefreshFieldOfView;

                void RefreshFieldOfView()
                {
                    int? angle = coordinate?.Position.Angle;

                    degrees.ReadOnly = radians.ReadOnly = yaw.ReadOnly = !angle.HasValue;
                    degrees.Text = (angle * degreesPerAngleUnit)?.ToString("R", CultureInfo.InvariantCulture) ?? "";
                    radians.Text = (angle * radiansPerAngleUnit)?.ToString("R", CultureInfo.InvariantCulture) ?? "";
                    yaw.Text = angle?.ToString(CultureInfo.CurrentCulture) ?? "";
                }

                void SetFieldOfView(string value, double scale)
                {
                    double units = Math.Round(double.Parse(value, CultureInfo.InvariantCulture) / scale);
                    if (units >= int.MinValue && units <= int.MaxValue)
                    {
                        SetYaw((int)units);
                    }
                    else
                    {
                        refreshFieldOfView?.Invoke();
                    }
                }

                void SetYaw(int angle)
                {
                    if (coordinate != null)
                    {
                        coordinate.Position.Angle = angle;
                    }

                    refreshFieldOfView?.Invoke();
                }
            }

            refreshCoordinate = Refresh;
            Refresh(index);

            void SelectCoordinate(string value)
            {
                ushort coordinateIndex = ushort.Parse(value);
                setIndex(coordinateIndex);
                refreshCoordinate?.Invoke(coordinateIndex);
            }

            void SetX(string value)
            {
                if (coordinate != null)
                {
                    coordinate.Position.Position.x = Utils.InvariantParse(value);
                }
            }

            void SetY(string value)
            {
                if (coordinate != null)
                {
                    coordinate.Position.Position.y = Utils.InvariantParse(value);
                }
            }

            void SetZ(string value)
            {
                if (coordinate != null)
                {
                    coordinate.Position.Position.z = Utils.InvariantParse(value);
                }
            }

            void Refresh(ushort coordinateIndex)
            {
                coordinate = coordinates != null && coordinateIndex < coordinates.Count ? coordinates[coordinateIndex] as TreeNodeMsgCoordinate : null;
                x.ReadOnly = y.ReadOnly = z.ReadOnly = coordinate == null;
                x.Text = coordinate?.Position.Position.x.ToString("R", CultureInfo.InvariantCulture) ?? "";
                y.Text = coordinate?.Position.Position.y.ToString("R", CultureInfo.InvariantCulture) ?? "";
                z.Text = coordinate?.Position.Position.z.ToString("R", CultureInfo.InvariantCulture) ?? "";
                refreshFieldOfView?.Invoke();
            }
        }

        public static void DrawCoordinate(Form1 form, TreeNodeMsgCoordinate coord)
        {
            PropertyEditorBuilder.CreateHeader("Coordinate");

            PropertyEditorBuilder.CreateInput("X", coord.Position.Position.x.ToString(CultureInfo.InvariantCulture), val => coord.Position.Position.x = Utils.InvariantParse(val), NumberBox.NumberMode.Float);
            PropertyEditorBuilder.CreateInput("Y", coord.Position.Position.y.ToString(CultureInfo.InvariantCulture), val => coord.Position.Position.y = Utils.InvariantParse(val), NumberBox.NumberMode.Float);
            PropertyEditorBuilder.CreateInput("Z", coord.Position.Position.z.ToString(CultureInfo.InvariantCulture), val => coord.Position.Position.z = Utils.InvariantParse(val), NumberBox.NumberMode.Float);

            PropertyEditorBuilder.CreateInput("Angle", OERotationY.ToAngle((ushort)coord.Position.Angle).ToString(), val => coord.Position.Angle = OERotationY.ToOERotation(Utils.InvariantParse(val)), NumberBox.NumberMode.Ushort);
            PropertyEditorBuilder.CreateInput("Angle (Rot Y)", coord.Position.Angle.ToString(), val => coord.Position.Angle = ushort.Parse(val), NumberBox.NumberMode.Ushort);
        }
    }
}
