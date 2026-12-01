using System;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace Kasa_Takip_Otomasyonu
{
    public partial class FrmLogin : Form
    {
        // Ortak veritabanı bağlantı sınıfımızdan nesne türetiyoruz
        private readonly Baglanti bgl = new Baglanti();

        public FrmLogin()
        {
            InitializeComponent();
        }

        // GİRİŞ YAP BUTONU
        private void btnGiris_Click(object sender, EventArgs e)
        {
            // Trim(): Kullanıcının yanlışlıkla bıraktığı baş ve son boşlukları temizler
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text.Trim();

            // Kutular boşsa veritabanına gereksiz sorgu atmadan kullanıcıyı uyarıyoruz (Validation)
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Kullanıcı adı ve şifre boş bırakılamaz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                // 'using' bloğu: Sorgu tamamlanınca açık kalan SQL bağlantısını RAM'den otomatik kapatır
                using (SqlConnection conn = bgl.Baglan())
                {
                    // COUNT(*): Girilen kullanıcı adı ve şifreyle eşleşen kaç kayıt olduğunu sayar (0 veya 1 döner)
                    // @user ve @pass parametreleri özellikle giriş ekranındaki SQL Injection saldırılarını engeller
                    string query = "SELECT COUNT(*) FROM Kullanicilar WHERE KullaniciAdi = @user AND Sifre = @pass";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@user", username);
                        cmd.Parameters.AddWithValue("@pass", password);

                        // ExecuteScalar(): Geriye tablo değil, tek bir hücrelik değer (kayıt sayısı) döndürür
                        int sonuc = (int)cmd.ExecuteScalar();

                        // Eşleşen kayıt varsa (sonuc > 0) giriş başarılıdır
                        if (sonuc > 0)
                        {
                            FrmDashboard frm = new FrmDashboard();
                            // Dashboard kapatıldığında gizli kalan bu giriş formunun da tamamen kapanmasını sağlar
                            frm.FormClosed += (s, args) => Application.Exit();
                            frm.Show();
                            this.Hide(); // Giriş ekranını gizle (Close yaparsak tüm uygulama kapanır)
                        }
                        else
                        {
                            MessageBox.Show("Kullanıcı adı veya şifre hatalı!", "Giriş Başarısız", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Veritabanı bağlantı hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ÇIKIŞ BUTONLARI (Designer bağlantıları bozulmasın diye ikisi de korunmuştur)
        private void btnExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void btnExit_Click_1(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void FrmLogin_Load(object sender, EventArgs e) { }
        private void FrmLogin_Load_1(object sender, EventArgs e) { }
    }
}