using System.Windows.Forms;

namespace CMNEdit
{
    partial class Pager
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            treeView1 = new TreeView();
            movePageUp = new Button();
            movePageDown = new Button();
            varTable = new TableLayoutPanel();
            label2 = new Label();
            label3 = new Label();
            textBox1 = new TextBox();
            panel1 = new Panel();
            varTable.SuspendLayout();
            SuspendLayout();
            // 
            // treeView1
            // 
            treeView1.Location = new System.Drawing.Point(17, 16);
            treeView1.Margin = new Padding(3, 4, 3, 4);
            treeView1.Name = "treeView1";
            treeView1.Size = new System.Drawing.Size(235, 448);
            treeView1.TabIndex = 0;
            treeView1.AfterSelect += treeView1_AfterSelect;
            treeView1.KeyDown += treeView1_KeyDown;
            // 
            // movePageUp
            // 
            movePageUp.Location = new System.Drawing.Point(32, 473);
            movePageUp.Margin = new Padding(3, 4, 3, 4);
            movePageUp.Name = "movePageUp";
            movePageUp.Size = new System.Drawing.Size(98, 31);
            movePageUp.TabIndex = 3;
            movePageUp.Text = "Move Up";
            movePageUp.UseVisualStyleBackColor = true;
            movePageUp.Click += movePageUp_Click;
            // 
            // movePageDown
            // 
            movePageDown.Location = new System.Drawing.Point(137, 473);
            movePageDown.Margin = new Padding(3, 4, 3, 4);
            movePageDown.Name = "movePageDown";
            movePageDown.Size = new System.Drawing.Size(91, 31);
            movePageDown.TabIndex = 4;
            movePageDown.Text = "Move Down";
            movePageDown.UseVisualStyleBackColor = true;
            movePageDown.Click += movePageDown_Click;
            // 
            // varTable
            // 
            varTable.AutoScroll = true;
            varTable.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            varTable.CellBorderStyle = TableLayoutPanelCellBorderStyle.Single;
            varTable.ColumnCount = 2;
            varTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 274F));
            varTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 363F));
            varTable.Controls.Add(label2, 0, 0);
            varTable.Controls.Add(label3, 0, 1);
            varTable.Controls.Add(textBox1, 1, 1);
            varTable.Controls.Add(panel1, 1, 2);
            varTable.Location = new System.Drawing.Point(259, 16);
            varTable.Margin = new Padding(3, 4, 3, 4);
            varTable.Name = "varTable";
            varTable.RowCount = 3;
            varTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 53F));
            varTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
            varTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
            varTable.Size = new System.Drawing.Size(637, 449);
            varTable.TabIndex = 6;
            // 
            // label2
            // 
            label2.Anchor = AnchorStyles.None;
            label2.AutoSize = true;
            label2.Font = new System.Drawing.Font("Segoe UI", 16F, System.Drawing.FontStyle.Bold);
            label2.Location = new System.Drawing.Point(16, 9);
            label2.Name = "label2";
            label2.Size = new System.Drawing.Size(244, 37);
            label2.TabIndex = 0;
            label2.Text = "Basic Information";
            // 
            // label3
            // 
            label3.Anchor = AnchorStyles.Right;
            label3.AutoSize = true;
            label3.Location = new System.Drawing.Point(198, 61);
            label3.Name = "label3";
            label3.Size = new System.Drawing.Size(74, 20);
            label3.TabIndex = 1;
            label3.Text = "SomeText";
            label3.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // textBox1
            // 
            textBox1.Location = new System.Drawing.Point(279, 59);
            textBox1.Margin = new Padding(3, 4, 3, 4);
            textBox1.Name = "textBox1";
            textBox1.Size = new System.Drawing.Size(271, 27);
            textBox1.TabIndex = 2;
            // 
            // panel1
            // 
            panel1.Location = new System.Drawing.Point(279, 93);
            panel1.Margin = new Padding(3, 4, 3, 4);
            panel1.Name = "panel1";
            panel1.Size = new System.Drawing.Size(229, 25);
            panel1.TabIndex = 3;
            // 
            // Pager
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(910, 513);
            Controls.Add(varTable);
            Controls.Add(movePageDown);
            Controls.Add(movePageUp);
            Controls.Add(treeView1);
            Margin = new Padding(3, 4, 3, 4);
            Name = "Pager";
            Text = "Pager";
            varTable.ResumeLayout(false);
            varTable.PerformLayout();
            ResumeLayout(false);

        }

        #endregion

        private TreeView treeView1;
        private Button movePageUp;
        private Button movePageDown;
        private TableLayoutPanel varTable;
        private Label label2;
        private Label label3;
        private TextBox textBox1;
        private Panel panel1;
    }
}