namespace MuznetApp
{
    partial class PeerForm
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
            lblMe = new Label();
            lstMe = new ListBox();
            lblHim = new Label();
            lstHim = new ListBox();
            btnSend = new Button();
            SuspendLayout();
            //
            // lblMe
            //
            lblMe.AutoSize = true;
            lblMe.Location = new Point(12, 9);
            lblMe.Name = "lblMe";
            lblMe.Size = new Size(26, 15);
            lblMe.TabIndex = 0;
            lblMe.Text = "Me";
            //
            // lstMe
            //
            lstMe.FormattingEnabled = true;
            lstMe.Location = new Point(12, 27);
            lstMe.Name = "lstMe";
            lstMe.Size = new Size(260, 244);
            lstMe.TabIndex = 1;
            lstMe.Format += lstSongs_Format;
            //
            // lblHim
            //
            lblHim.AutoSize = true;
            lblHim.Location = new Point(288, 9);
            lblHim.Name = "lblHim";
            lblHim.Size = new Size(30, 15);
            lblHim.TabIndex = 2;
            lblHim.Text = "Him";
            //
            // lstHim
            //
            lstHim.FormattingEnabled = true;
            lstHim.Location = new Point(288, 27);
            lstHim.Name = "lstHim";
            lstHim.Size = new Size(260, 244);
            lstHim.TabIndex = 3;
            lstHim.Format += lstSongs_Format;
            //
            // btnSend
            //
            btnSend.Location = new Point(12, 283);
            btnSend.Name = "btnSend";
            btnSend.Size = new Size(260, 30);
            btnSend.TabIndex = 4;
            btnSend.Text = "Send";
            btnSend.UseVisualStyleBackColor = true;
            btnSend.Click += btnSend_Click;
            //
            // PeerForm
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(560, 325);
            Controls.Add(btnSend);
            Controls.Add(lstHim);
            Controls.Add(lblHim);
            Controls.Add(lstMe);
            Controls.Add(lblMe);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Name = "PeerForm";
            StartPosition = FormStartPosition.Manual;
            Text = "PeerForm";
            FormClosed += PeerForm_FormClosed;
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblMe;
        private ListBox lstMe;
        private Label lblHim;
        private ListBox lstHim;
        private Button btnSend;
    }
}
