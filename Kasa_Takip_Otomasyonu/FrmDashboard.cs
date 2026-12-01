using System;
using System.Data.SqlClient;
using System.Windows.Forms;
// Grafik (Chart) kontrollerini kod tarafında yönetebilmek için eklediğimiz kütüphane
using System.Windows.Forms.DataVisualization.Charting;

namespace Kasa_Takip_Otomasyonu
{
    public partial class FrmDashboard : Form
    {
        // Ortak veritabanı bağlantı sınıfımızdan nesne türetiyoruz
        private readonly Baglanti bgl = new Baglanti();

        public FrmDashboard()
        {
            InitializeComponent();
        }

        // Form ekrana ilk açıldığında kartları ve grafikleri otomatik doldurur
        private void FrmDashboard_Load(object sender, EventArgs e)
        {
            KartVerileriniGetir();
            GrafikleriDoldur();
        }

        // ÜSTTEKİ 3 İSTATİSTİK KARTINI DOLDURAN METOT (ExecuteScalar Kullanımı)
        private void KartVerileriniGetir()
        {
            try
            {
                // 'using' bloğu: Sorgu bitince açık kalan SQL bağlantısını bellekten otomatik temizler
                using (SqlConnection conn = bgl.Baglan())
                {
                    // 1. MAVİ KART: Tüm kasalardaki toplam bakiye
                    // ISNULL(..., 0): Tabloda hiç kayıt yoksa NULL dönüp programın çökmesini engeller, 0 döndürür
                    SqlCommand cmdBakiye = new SqlCommand("SELECT ISNULL(SUM(Bakiye), 0) FROM Kasalar", conn);

                    // ExecuteScalar(): Tablo değil, tek bir hücrelik sayısal sonuç (toplam, adet vb.) döndüren sorgularda kullanılır
                    decimal toplamBakiye = Convert.ToDecimal(cmdBakiye.ExecuteScalar());
                    lblToplamBakiye.Text = toplamBakiye.ToString("N2") + " ₺"; // N2: Sayıyı binlik ayraçlı ve 2 ondalıklı formatlar

                    // 2. YEŞİL KART: İçinde bulunduğumuz yıl ve aydaki toplam gelir
                    string queryGelir = @"SELECT ISNULL(SUM(Tutar), 0) FROM GelirGiderler 
                                          WHERE IslemTuru = N'Gelir' 
                                          AND MONTH(Tarih) = MONTH(GETDATE()) 
                                          AND YEAR(Tarih) = YEAR(GETDATE())";
                    SqlCommand cmdGelir = new SqlCommand(queryGelir, conn);
                    decimal aylikGelir = Convert.ToDecimal(cmdGelir.ExecuteScalar());
                    lblAylikGelir.Text = aylikGelir.ToString("N2") + " ₺";

                    // 3. KIRMIZI KART: İçinde bulunduğumuz yıl ve aydaki toplam gider
                    string queryGider = @"SELECT ISNULL(SUM(Tutar), 0) FROM GelirGiderler 
                                          WHERE IslemTuru = N'Gider' 
                                          AND MONTH(Tarih) = MONTH(GETDATE()) 
                                          AND YEAR(Tarih) = YEAR(GETDATE())";
                    SqlCommand cmdGider = new SqlCommand(queryGider, conn);
                    decimal aylikGider = Convert.ToDecimal(cmdGider.ExecuteScalar());
                    lblAylikGider.Text = aylikGider.ToString("N2") + " ₺";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kart verileri yüklenemedi: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ALTTAKİ 2 GRAFİĞİ CANLI VERİYLE DOLDURAN METOT (SqlDataReader Kullanımı)
        private void GrafikleriDoldur()
        {
            try
            {
                using (SqlConnection conn = bgl.Baglan())
                {
                    // SOL GRAFİK (Sütun Grafiği): Kasalar ve bakiyeleri
                    chart1.Series.Clear(); // Tasarımda gelen varsayılan boş seriyi temizliyoruz
                    var seriKasa = chart1.Series.Add("Kasa Bakiyesi");
                    seriKasa.ChartType = SeriesChartType.Column; // Grafik tipini Sütun (Column) yapıyoruz

                    SqlCommand cmdKasa = new SqlCommand("SELECT KasaAd, Bakiye FROM Kasalar", conn);

                    // SqlDataReader: Veritabanından gelen satırları tek tek ve hızlı okumak için kullanılan okuyucudur
                    using (SqlDataReader drKasa = cmdKasa.ExecuteReader())
                    {
                        // drKasa.Read(): Okunacak satır kaldığı sürece döngü devam eder
                        while (drKasa.Read())
                        {
                            // X eksenine Kasa Adını, Y eksenine Bakiye tutarını ekliyoruz
                            seriKasa.Points.AddXY(drKasa["KasaAd"].ToString(), drKasa["Bakiye"]);
                        }
                    }

                    // SAĞ GRAFİK (Pasta Grafiği): Kategorilere göre gider dağılımı
                    chart2.Series.Clear();
                    var seriKategori = chart2.Series.Add("Gider Dağılımı");
                    seriKategori.ChartType = SeriesChartType.Pie; // Grafik tipini Pasta (Pie) yapıyoruz

                    // INNER JOIN: GelirGiderler ile Kategoriler tablosunu birleştirip kategori adını alıyoruz
                    // GROUP BY: Her kategorinin giderlerini kendi içinde gruplayıp SUM ile topluyoruz
                    string queryKategori = @"SELECT K.KategoriAd, ISNULL(SUM(G.Tutar), 0) AS Toplam 
                                             FROM GelirGiderler G 
                                             INNER JOIN Kategoriler K ON G.KategoriId = K.KategoriId 
                                             WHERE G.IslemTuru = N'Gider' 
                                             GROUP BY K.KategoriAd";

                    SqlCommand cmdKat = new SqlCommand(queryKategori, conn);
                    using (SqlDataReader drKat = cmdKat.ExecuteReader())
                    {
                        while (drKat.Read())
                        {
                            seriKategori.Points.AddXY(drKat["KategoriAd"].ToString(), drKat["Toplam"]);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Grafik verileri yüklenemedi: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // SOL MENÜ GEÇİŞLERİ
        private void btnCategoriesForm_Click(object sender, EventArgs e)
        {
            FrmCategories frm = new FrmCategories();
            frm.FormClosed += (s, args) => Application.Exit();
            frm.Show();
            this.Hide();
        }

        private void frmBanksForm_Click(object sender, EventArgs e)
        {
            FrmKasalar frm = new FrmKasalar();
            frm.FormClosed += (s, args) => Application.Exit();
            frm.Show();
            this.Hide();
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
        }
    }
}