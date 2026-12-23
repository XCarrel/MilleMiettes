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
            lstPeers = new ListBox();
            SuspendLayout();
            //
            // lstPeers
            //
            lstPeers.Dock = DockStyle.Fill;
            lstPeers.FormattingEnabled = true;
            lstPeers.Name = "lstPeers";
            lstPeers.TabIndex = 0;
            //
            // PeerForm
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(620, 325);
            Controls.Add(lstPeers);
            Name = "PeerForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "PeerForm";
            FormClosed += PeerForm_FormClosed;
            Shown += PeerForm_Shown;
            ResumeLayout(false);
        }

        #endregion

        private ListBox lstPeers;
    }
}
