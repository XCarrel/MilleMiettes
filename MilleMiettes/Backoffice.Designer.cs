namespace MilleMiettes
{
    partial class Backoffice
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
            pictureBoxLogo = new PictureBox();
            labelBusinessName = new Label();
            labelBusinessId = new Label();
            groupBoxSpecial = new GroupBox();
            buttonDeliver = new Button();
            labelDeliveryUnit = new Label();
            numericUpDownDeliveryQuantity = new NumericUpDown();
            labelSpecialCurrency = new Label();
            numericUpDownSpecialPrice = new NumericUpDown();
            labelSpecialId = new Label();
            labelSpecialName = new Label();
            pictureBoxSpecial = new PictureBox();
            labelOpenStatus = new Label();
            buttonOpeningHours = new Button();
            labelTime = new Label();
            label1 = new Label();
            lblBankAccountBalance = new Label();
            comboBoxBroker = new ComboBox();
            cmdMusic = new Button();
            ((System.ComponentModel.ISupportInitialize)pictureBoxLogo).BeginInit();
            groupBoxSpecial.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)numericUpDownDeliveryQuantity).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numericUpDownSpecialPrice).BeginInit();
            ((System.ComponentModel.ISupportInitialize)pictureBoxSpecial).BeginInit();
            SuspendLayout();
            // 
            // pictureBoxLogo
            // 
            pictureBoxLogo.Location = new Point(20, 20);
            pictureBoxLogo.Name = "pictureBoxLogo";
            pictureBoxLogo.Size = new Size(300, 150);
            pictureBoxLogo.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBoxLogo.TabIndex = 0;
            pictureBoxLogo.TabStop = false;
            // 
            // labelBusinessName
            // 
            labelBusinessName.AutoSize = true;
            labelBusinessName.Font = new Font("Segoe UI", 20F, FontStyle.Bold);
            labelBusinessName.Location = new Point(340, 50);
            labelBusinessName.Name = "labelBusinessName";
            labelBusinessName.Size = new Size(0, 37);
            labelBusinessName.TabIndex = 1;
            // 
            // labelBusinessId
            // 
            labelBusinessId.AutoSize = true;
            labelBusinessId.ForeColor = SystemColors.GrayText;
            labelBusinessId.Location = new Point(344, 100);
            labelBusinessId.Name = "labelBusinessId";
            labelBusinessId.Size = new Size(0, 15);
            labelBusinessId.TabIndex = 2;
            // 
            // groupBoxSpecial
            // 
            groupBoxSpecial.Controls.Add(buttonDeliver);
            groupBoxSpecial.Controls.Add(labelDeliveryUnit);
            groupBoxSpecial.Controls.Add(numericUpDownDeliveryQuantity);
            groupBoxSpecial.Controls.Add(labelSpecialCurrency);
            groupBoxSpecial.Controls.Add(numericUpDownSpecialPrice);
            groupBoxSpecial.Controls.Add(labelSpecialId);
            groupBoxSpecial.Controls.Add(labelSpecialName);
            groupBoxSpecial.Controls.Add(pictureBoxSpecial);
            groupBoxSpecial.Location = new Point(20, 190);
            groupBoxSpecial.Name = "groupBoxSpecial";
            groupBoxSpecial.Size = new Size(720, 330);
            groupBoxSpecial.TabIndex = 3;
            groupBoxSpecial.TabStop = false;
            groupBoxSpecial.Text = "Spécial";
            // 
            // buttonDeliver
            // 
            buttonDeliver.Font = new Font("Segoe UI", 12F);
            buttonDeliver.Location = new Point(560, 230);
            buttonDeliver.Name = "buttonDeliver";
            buttonDeliver.Size = new Size(120, 36);
            buttonDeliver.TabIndex = 7;
            buttonDeliver.Text = "Livrer";
            buttonDeliver.UseVisualStyleBackColor = true;
            buttonDeliver.Click += buttonDeliver_Click;
            // 
            // labelDeliveryUnit
            // 
            labelDeliveryUnit.AutoSize = true;
            labelDeliveryUnit.Font = new Font("Segoe UI", 16F);
            labelDeliveryUnit.Location = new Point(436, 232);
            labelDeliveryUnit.Name = "labelDeliveryUnit";
            labelDeliveryUnit.Size = new Size(74, 30);
            labelDeliveryUnit.TabIndex = 6;
            labelDeliveryUnit.Text = "pièces";
            // 
            // numericUpDownDeliveryQuantity
            // 
            numericUpDownDeliveryQuantity.Font = new Font("Segoe UI", 16F);
            numericUpDownDeliveryQuantity.Location = new Point(320, 230);
            numericUpDownDeliveryQuantity.Maximum = new decimal(new int[] { 1000, 0, 0, 0 });
            numericUpDownDeliveryQuantity.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            numericUpDownDeliveryQuantity.Name = "numericUpDownDeliveryQuantity";
            numericUpDownDeliveryQuantity.Size = new Size(110, 36);
            numericUpDownDeliveryQuantity.TabIndex = 5;
            numericUpDownDeliveryQuantity.TextAlign = HorizontalAlignment.Right;
            numericUpDownDeliveryQuantity.Value = new decimal(new int[] { 1, 0, 0, 0 });
            // 
            // labelSpecialCurrency
            // 
            labelSpecialCurrency.AutoSize = true;
            labelSpecialCurrency.Font = new Font("Segoe UI", 16F);
            labelSpecialCurrency.Location = new Point(436, 162);
            labelSpecialCurrency.Name = "labelSpecialCurrency";
            labelSpecialCurrency.Size = new Size(54, 30);
            labelSpecialCurrency.TabIndex = 4;
            labelSpecialCurrency.Text = "CHF";
            // 
            // numericUpDownSpecialPrice
            // 
            numericUpDownSpecialPrice.DecimalPlaces = 2;
            numericUpDownSpecialPrice.Font = new Font("Segoe UI", 16F);
            numericUpDownSpecialPrice.Increment = new decimal(new int[] { 10, 0, 0, 131072 });
            numericUpDownSpecialPrice.Location = new Point(320, 160);
            numericUpDownSpecialPrice.Maximum = new decimal(new int[] { 1000, 0, 0, 0 });
            numericUpDownSpecialPrice.Name = "numericUpDownSpecialPrice";
            numericUpDownSpecialPrice.Size = new Size(110, 36);
            numericUpDownSpecialPrice.TabIndex = 3;
            numericUpDownSpecialPrice.TextAlign = HorizontalAlignment.Right;
            // 
            // labelSpecialId
            // 
            labelSpecialId.AutoSize = true;
            labelSpecialId.ForeColor = SystemColors.GrayText;
            labelSpecialId.Location = new Point(323, 120);
            labelSpecialId.Name = "labelSpecialId";
            labelSpecialId.Size = new Size(0, 15);
            labelSpecialId.TabIndex = 2;
            // 
            // labelSpecialName
            // 
            labelSpecialName.AutoSize = true;
            labelSpecialName.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            labelSpecialName.Location = new Point(320, 80);
            labelSpecialName.Name = "labelSpecialName";
            labelSpecialName.Size = new Size(0, 30);
            labelSpecialName.TabIndex = 1;
            // 
            // pictureBoxSpecial
            // 
            pictureBoxSpecial.Location = new Point(20, 30);
            pictureBoxSpecial.Name = "pictureBoxSpecial";
            pictureBoxSpecial.Size = new Size(280, 280);
            pictureBoxSpecial.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBoxSpecial.TabIndex = 0;
            pictureBoxSpecial.TabStop = false;
            // 
            // labelOpenStatus
            // 
            labelOpenStatus.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            labelOpenStatus.ForeColor = Color.White;
            labelOpenStatus.Location = new Point(300, 535);
            labelOpenStatus.Name = "labelOpenStatus";
            labelOpenStatus.Size = new Size(300, 32);
            labelOpenStatus.TabIndex = 4;
            labelOpenStatus.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // buttonOpeningHours
            // 
            buttonOpeningHours.Location = new Point(620, 535);
            buttonOpeningHours.Name = "buttonOpeningHours";
            buttonOpeningHours.Size = new Size(120, 32);
            buttonOpeningHours.TabIndex = 6;
            buttonOpeningHours.Text = "Horaires";
            buttonOpeningHours.UseVisualStyleBackColor = true;
            buttonOpeningHours.Click += buttonOpeningHours_Click;
            // 
            // labelTime
            // 
            labelTime.AutoSize = true;
            labelTime.Font = new Font("Segoe UI", 12F);
            labelTime.Location = new Point(20, 540);
            labelTime.Name = "labelTime";
            labelTime.Size = new Size(0, 21);
            labelTime.TabIndex = 5;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(259, 616);
            label1.Name = "label1";
            label1.Size = new Size(165, 15);
            label1.TabIndex = 7;
            label1.Text = "Sur notre compte, nous avons";
            // 
            // lblBankAccountBalance
            // 
            lblBankAccountBalance.AutoSize = true;
            lblBankAccountBalance.Location = new Point(456, 616);
            lblBankAccountBalance.Name = "lblBankAccountBalance";
            lblBankAccountBalance.Size = new Size(12, 15);
            lblBankAccountBalance.TabIndex = 7;
            lblBankAccountBalance.Text = "-";
            // 
            // comboBoxBroker
            // 
            comboBoxBroker.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBoxBroker.Location = new Point(20, 612);
            comboBoxBroker.Name = "comboBoxBroker";
            comboBoxBroker.Size = new Size(200, 23);
            comboBoxBroker.TabIndex = 8;
            // 
            // cmdMusic
            // 
            cmdMusic.Location = new Point(620, 606);
            cmdMusic.Name = "cmdMusic";
            cmdMusic.Size = new Size(120, 32);
            cmdMusic.TabIndex = 6;
            cmdMusic.Text = "Musique";
            cmdMusic.UseVisualStyleBackColor = true;
            cmdMusic.Click += cmdMusic_Click;
            // 
            // Backoffice
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(760, 650);
            Controls.Add(comboBoxBroker);
            Controls.Add(lblBankAccountBalance);
            Controls.Add(label1);
            Controls.Add(labelTime);
            Controls.Add(cmdMusic);
            Controls.Add(buttonOpeningHours);
            Controls.Add(labelOpenStatus);
            Controls.Add(groupBoxSpecial);
            Controls.Add(labelBusinessId);
            Controls.Add(labelBusinessName);
            Controls.Add(pictureBoxLogo);
            Name = "Backoffice";
            Text = "Backoffice";
            ((System.ComponentModel.ISupportInitialize)pictureBoxLogo).EndInit();
            groupBoxSpecial.ResumeLayout(false);
            groupBoxSpecial.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)numericUpDownDeliveryQuantity).EndInit();
            ((System.ComponentModel.ISupportInitialize)numericUpDownSpecialPrice).EndInit();
            ((System.ComponentModel.ISupportInitialize)pictureBoxSpecial).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private PictureBox pictureBoxLogo;
        private Label labelBusinessName;
        private Label labelBusinessId;
        private GroupBox groupBoxSpecial;
        private NumericUpDown numericUpDownSpecialPrice;
        private Label labelSpecialCurrency;
        private NumericUpDown numericUpDownDeliveryQuantity;
        private Label labelDeliveryUnit;
        private Button buttonDeliver;
        private Label labelSpecialId;
        private Label labelSpecialName;
        private PictureBox pictureBoxSpecial;
        private Label labelOpenStatus;
        private Button buttonOpeningHours;
        private Label labelTime;
        private Label label1;
        private Label lblBankAccountBalance;
        private ComboBox comboBoxBroker;
        private Button cmdMusic;
    }
}
