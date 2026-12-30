using YakuzaDataTypes.MSG;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static Microsoft.IO.RecyclableMemoryStreamManager;

namespace CMNEdit
{
    internal class TreeNodeMsgGroup : TreeNode
    {
        public MsgGroup Group;

        public TreeNodeMsgGroup()
        {

        }

        public TreeNodeMsgGroup(MsgGroup group)
        {
            Group = group;
            Text = "Group";

            foreach (var mEvent in Group.Events)
                Nodes.Add(new TreeNodeMsgEvent(mEvent));
        }

        public override object Clone()
        {
            TreeNodeMsgGroup cloned = (TreeNodeMsgGroup)base.Clone();
            cloned.Group = Group.Copy();

            var clonedPages = cloned.Nodes.Cast<TreeNodeMsgEvent>().ToList();
            var pageCopies = Nodes.Cast<TreeNodeMsgEvent>()
                .Zip(clonedPages, (original, copy) => (original.Event, copy))
                .ToDictionary(page => page.Event, page => page.copy.Event);

            foreach (var page in clonedPages)
            {
                foreach (TreeNodeMsgProperty property in page.Nodes)
                {
                    if (property.Property is MsgPropJumpToPage jump && jump.TargetPage != null
                        && pageCopies.TryGetValue(jump.TargetPage, out var targetCopy))
                        jump.TargetPage = targetCopy;
                }
            }

            return cloned;
        }
    }
}
