#nullable disable

using System;
using System.Globalization;
using YakuzaDataTypes.MSG;

namespace CMNEdit
{
    internal static partial class DrawMSG
    {
        private static void DrawMovement(Form1 form, TreeNodeMsgProperty node, MsgPropMoveToEntityY0 movement)
        {
            var firstNode = movement.IsContinuation ? node.PrevNode as TreeNodeMsgProperty : node;
            var routeNode = movement.IsContinuation ? node : node.NextNode as TreeNodeMsgProperty;
            var first = (firstNode?.Property as MsgPropMoveToEntityY0) is { IsContinuation: false } start ? start : null;
            var route = (routeNode?.Property as MsgPropMoveToEntityY0) is { IsContinuation: true } end ? end : null;

            PropertyEditorBuilder.CreateHeader("Movement (030E)");
            if (first != null)
            {
                DrawMovementUID("Mover UID (hex, 0 = player)", first.MoverOrRouteUID, value => first.MoverOrRouteUID = value);
                DrawMovementUID("Destination UID (hex, 2 = unset)", first.ReferenceUID, value => first.ReferenceUID = value);
                DrawMovementByte("Movement option", first.MovementOption, value => first.MovementOption = value);
                DrawMovementByte("Offset direction", first.OffsetDirection, value => first.OffsetDirection = value);
                DrawMovementByte("Offset distance (1/50 units)", first.OffsetDistance, value => first.OffsetDistance = value);
            }

            if (route != null)
            {
                DrawMovementUID("Route Entity UID", route.MoverOrRouteUID, value => route.MoverOrRouteUID = value);
                DrawMovementUID("Face UID", route.ReferenceUID, value => route.ReferenceUID = value);
                CreatePropertySelector("Movement Type", (int)route.Movement, new[] { "Walk", "Run", "Run" }, index => route.Movement = (MsgPropMoveToEntityY0.MovementType)index);
            }

            PropertyEditorBuilder.CreateInput("Start Tick", movement.StartTick.ToString(), SetStartTick, NumberBox.NumberMode.Ushort);

            if (first == null || route == null)
            {
                PropertyEditorBuilder.CreateInput("Pair", "Adjacent movement record missing", null, readOnly: true);
                return;
            }

            if (routeNode.NextNode is TreeNodeMsgProperty speedNode && speedNode.Property is MsgPropMoveSpeedOverride speed && speed.MoverUID == first.MoverOrRouteUID)
            {
                PropertyEditorBuilder.CreateButton("Edit Speed Override", () => SelectMovementNode(form, speedNode));
                return;
            }

            var parent = node.Parent;
            var button = PropertyEditorBuilder.CreateButton("Add Speed Override", AddSpeedOverride);
            button.Enabled = parent != null && parent.Nodes.Count < byte.MaxValue;

            void SetStartTick(string value)
            {
                ushort tick = ushort.Parse(value);

                if (first != null)
                {
                    first.StartTick = tick;
                }

                if (route != null)
                {
                    route.StartTick = tick;
                }
            }

            void AddSpeedOverride()
            {
                if (parent == null || parent.Nodes.Count >= byte.MaxValue)
                {
                    return;
                }

                byte speedValue = route.Movement == MsgPropMoveToEntityY0.MovementType.Walk ? (byte)40 : (byte)140;
                var speedOverride = new MsgPropMoveSpeedOverride { MoverUID = first.MoverOrRouteUID, StartTick = first.StartTick, Speed = speedValue };
                var added = new TreeNodeMsgProperty(speedOverride);

                parent.Nodes.Insert(routeNode.Index + 1, added);
                SelectMovementNode(form, added);
            }
        }

        private static void SelectMovementNode(Form1 form, TreeNodeMsgProperty node)
        {
            form.nodesTree.SelectedNode = node;
            form.ProcessSelectedNode(node);
        }

        private static void DrawMovementSpeed(MsgPropMoveSpeedOverride speed)
        {
            PropertyEditorBuilder.CreateHeader("Movement Speed");
            DrawMovementUID("Mover UID", speed.MoverUID, value => speed.MoverUID = value);
            PropertyEditorBuilder.CreateInput("Start Tick", speed.StartTick.ToString(), value => speed.StartTick = ushort.Parse(value), NumberBox.NumberMode.Ushort);

            var requestedSpeed = PropertyEditorBuilder.CreateInput("Requested speed", SpeedText(), null, readOnly: true);
            DrawMovementByte("Speed (1/40 units)", speed.Speed, SetSpeed);
            DrawMovementByte("Parameter at +03", speed.Parameter3, value => speed.Parameter3 = value);
            DrawMovementByte("Parameter at +05", speed.Parameter5, value => speed.Parameter5 = value);

            string SpeedText() => speed.RequestedSpeed.ToString("0.###", CultureInfo.InvariantCulture);

            void SetSpeed(byte value)
            {
                speed.Speed = value;
                requestedSpeed.Text = SpeedText();
            }
        }

        private static void DrawMovementUID(string label, int uid, Action<int> set)
        {
            PropertyEditorBuilder.CreateInput(label, uid.ToString("X8"), value => set(int.Parse(value, NumberStyles.HexNumber)), NumberBox.NumberMode.UInt, hex: true);
        }

        private static void DrawMovementByte(string label, byte value, Action<byte> set)
        {
            PropertyEditorBuilder.CreateInput(label, value.ToString(), text => set(byte.Parse(text)), NumberBox.NumberMode.Byte);
        }
    }
}
