using Asisteer.Services;

namespace Asisteer.Tests;

public class CvFormFillTests
{
    private const string Cv = "Işıl Örnekoğlu\nGedik Üniversitesi - Bilgisayar Mühendisliği\nBeceriler: Python, SQL, Veri Analizi\nRulman titreşim verisi üzerinde bitirme projesi yaptım.\nhttps://github.com/ornek-kisi\nhttps://www.linkedin.com/in/ornek-kisi\nhttps://ornek.dev/projeler";

    [Fact]
    public void Links_go_to_github_and_the_other_list()
    {
        var pick = CvLinks.From(Cv + "\nhttps://github.com/ornek-kisi.\nhttps://github.com/ikinci-hesap");

        Assert.Equal("https://github.com/ornek-kisi", pick.GithubUrl);
        Assert.Contains("https://www.linkedin.com/in/ornek-kisi", pick.OtherLinks);
        Assert.Contains("https://ornek.dev/projeler", pick.OtherLinks);
        Assert.Contains("https://github.com/ikinci-hesap", pick.OtherLinks);
        Assert.DoesNotContain("https://github.com/ornek-kisi", pick.OtherLinks);
    }

    [Fact]
    public void Plain_profile_addresses_and_emails_are_separated()
    {
        var pick = CvLinks.From("GitHub: github.com/ornek-kisi\nLinkedIn: linkedin.com/in/ornek-kisi\nPosta: a.b@example.com");

        Assert.Equal("https://github.com/ornek-kisi", pick.GithubUrl);
        Assert.Equal(["https://linkedin.com/in/ornek-kisi"], pick.OtherLinks);
    }

    [Fact]
    public void Empty_text_has_no_links()
    {
        var pick = CvLinks.From("   ");
        Assert.Equal("", pick.GithubUrl);
        Assert.Empty(pick.OtherLinks);
    }

    [Fact]
    public void Third_person_summary_is_rewritten_from_the_document()
    {
        var goal = StudentVoice.Intro(
            "Gedik Üniversitesi",
            "Bilgisayar Mühendisliği",
            ["Python", "SQL"],
            "Sensör verisi üzerinde çalışmak isteyen bir öğrenci.",
            Cv);

        Assert.Equal("Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim. Python ve SQL alanlarında çalışmaktayım. Rulman titreşim verisi üzerinde bitirme projesi yaptım.", goal);
    }

    [Fact]
    public void First_person_text_that_stays_inside_the_document_is_kept()
    {
        const string spoken = "Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim. Rulman titreşim verisi üzerinde bitirme projesi yaptım. Python ve SQL alanlarında çalışmaktayım.";
        var goal = StudentVoice.Intro("Gedik Üniversitesi", "Bilgisayar Mühendisliği", ["Python", "SQL"], spoken, Cv);
        Assert.Contains("Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim.", goal);
        Assert.Contains("Rulman titreşim verisi üzerinde bitirme projesi yaptım.", goal);
        Assert.Contains("Python ve SQL alanlarında çalışmaktayım.", goal);
    }

    [Fact]
    public void Invented_first_person_claim_is_replaced()
    {
        var goal = StudentVoice.Intro(
            "Gedik Üniversitesi",
            "Bilgisayar Mühendisliği",
            ["Python"],
            "Bilgisayar Mühendisliği öğrencisiyim. Kubernetes ile beş yıl Google'da çalıştım.",
            Cv);

        Assert.Equal("Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim. Python alanlarında çalışmaktayım. Rulman titreşim verisi üzerinde bitirme projesi yaptım.", goal);
        Assert.DoesNotContain("Kubernetes", goal);
        Assert.DoesNotContain("Google", goal);
    }

    [Fact]
    public void Project_and_internship_lines_are_added_and_personal_lines_are_not()
    {
        const string cv = """
            Ayşe Yılmaz
            Gedik Üniversitesi Bilgisayar Mühendisliği
            Doğum Tarihi: 01.01.2000
            Adres: Örnek Mah. No 5
            Beceriler: Python, SQL
            Staj: Kent kart verisi üzerinde raporlama yaptım.
            Bitirme projesi: Rulman titreşim verisi analizi
            https://github.com/ornek-kisi
            """;

        var goal = StudentVoice.Intro("Gedik Üniversitesi", "Bilgisayar Mühendisliği", ["Python", "SQL"], "kısa", cv);

        Assert.Contains("Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim.", goal);
        Assert.Contains("Python ve SQL alanlarında çalışmaktayım.", goal);
        Assert.Contains("Kent kart verisi üzerinde raporlama yaptım.", goal);
        Assert.Contains("Bitirme projesi Rulman titreşim verisi analizi üzerinde çalışmaktayım.", goal);
        Assert.DoesNotContain("01.01.2000", goal);
        Assert.DoesNotContain("Örnek Mah", goal);
        Assert.DoesNotContain("github.com", goal);
        Assert.True(goal.Split('.', StringSplitOptions.RemoveEmptyEntries).Length >= 4);
    }

    [Fact]
    public void A_short_model_intro_is_kept_when_it_stays_inside_the_cv()
    {
        const string cv = """
            Ayşe Yılmaz
            Hakkında
            Makine öğrenmesi ve veri görselleştirme ile ilgileniyorum. Takım çalışmalarında yer alıyorum.
            Eğitim
            Gedik Üniversitesi Bilgisayar Mühendisliği
            Beceriler: Python, SQL
            Bitirme projesi: Rulman titreşim verisi analizi
            """;
        const string spoken = "Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim. Makine öğrenmesi ile ilgileniyorum. Bitirme projemde rulman titreşim verisi analizi üzerinde çalıştım.";

        var goal = StudentVoice.Intro("Gedik Üniversitesi", "Bilgisayar Mühendisliği", ["Python", "SQL"], spoken, cv);

        Assert.Contains("Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim.", goal);
        Assert.Contains("Makine öğrenmesi", goal);
        Assert.Contains("rulman titreşim verisi analizi", goal);
        Assert.DoesNotContain("\n\n", goal);
        Assert.InRange(goal.Split('.', StringSplitOptions.RemoveEmptyEntries).Length, 4, 8);
    }

    [Fact]
    public void Address_at_the_top_of_the_cv_is_left_out_and_the_intro_stays_short()
    {
        const string cv = """
            Ayşe Yılmaz
            Adres
            Örnek Mah. Cumhuriyet Cad. No:12
            Kadıköy / İstanbul
            Eğitim
            Gedik Üniversitesi Bilgisayar Mühendisliği
            Beceriler: Python, SQL
            Staj: Kent kart verisi üzerinde raporlama yaptım.
            Proje: Rulman titreşim verisi analizi
            Proje: Sensör panosu tasarladım.
            """;

        var goal = StudentVoice.Intro(
            "Gedik Üniversitesi",
            "Bilgisayar Mühendisliği",
            ["Python", "SQL"],
            "Örnek Mah. Cumhuriyet Cad. No:12 adresinde oturuyorum. Python alanlarında çalışmaktayım.",
            cv);

        Assert.DoesNotContain("Örnek Mah", goal);
        Assert.DoesNotContain("Cumhuriyet", goal);
        Assert.DoesNotContain("Kadıköy", goal);
        Assert.DoesNotContain("oturuyorum", goal);
        Assert.Contains("Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim.", goal);
        Assert.Contains("çalışmaktayım.", goal);
        Assert.Contains("Kent kart verisi üzerinde raporlama yaptım.", goal);
        Assert.InRange(goal.Split('.', StringSplitOptions.RemoveEmptyEntries).Length, 2, 8);
    }

    [Fact]
    public void About_prose_stays_and_the_address_and_a_second_skill_list_do_not()
    {
        const string cv = """
            Ayşe Yılmaz
            Ahmet Yesevi Mah. Pendik/İstanbul
            Hakkında
            Oyun geliştirme ve üç boyutlu modelleme ile ilgileniyorum.
            Eğitim
            İstanbul Gedik Üniversitesi Bilgisayar Mühendisliği
            Beceriler: Unreal Engine, C#, Blender
            başarımı projelerle birlikte
            Proje: Bir oyun sahnesi tasarladım.
            """;

        var goal = StudentVoice.Intro(
            "İstanbul Gedik Üniversitesi",
            "Bilgisayar Mühendisliği",
            ["Unreal Engine", "C#", "Blender", "ASP.NET Core"],
            "Unreal Engine, Python, Blender ve C++ alanlarında çalışmaktayım. Ahmet Yesevi Mah. Pendik/İstanbul.",
            cv);

        Assert.DoesNotContain("\n\n", goal);
        Assert.Contains("Oyun geliştirme ve üç boyutlu modelleme ile ilgileniyorum.", goal);
        Assert.DoesNotContain("Ahmet Yesevi", goal);
        Assert.DoesNotContain("Pendik", goal);
        Assert.DoesNotContain("başarımı", goal);
        Assert.Contains("Bir oyun sahnesi tasarladım.", goal);
        Assert.DoesNotContain("\n\n", goal);
        Assert.True(goal.Length < 1200);
        Assert.Equal(1, goal.Split("alanlarında çalışmaktayım").Length - 1);
    }

    [Fact]
    public void Profile_heading_is_copied_and_the_extra_sentences_do_not_repeat_it()
    {
        const string cv = """
            Ayşe Yılmaz
            Ahmet Yesevi Mah. Pendik/İstanbul
            Profil
            Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim. Python ve SQL ile ilgileniyorum.
            Bitirme projesi: Rulman titreşim verisi analizi
            Staj: Sensör verisi üzerinde raporlama yaptım.
            """;

        var goal = StudentVoice.Intro("Gedik Üniversitesi", "Bilgisayar Mühendisliği", ["Python", "SQL"], "", cv);

        Assert.DoesNotContain("\n\n", goal);
        Assert.Contains("Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim.", goal);
        Assert.Contains("Python ve SQL ile ilgileniyorum.", goal);
        Assert.DoesNotContain("Ahmet Yesevi", goal);
        Assert.DoesNotContain("Pendik", goal);
        Assert.Contains("Rulman titreşim verisi analizi", goal);
        Assert.Contains("raporlama yaptım", goal);
        Assert.InRange(goal.Split('.', StringSplitOptions.RemoveEmptyEntries).Length, 2, 8);
    }

    [Fact]
    public void Cv_without_an_about_section_still_gets_an_intro()
    {
        var goal = StudentVoice.Intro(
            "Gedik Üniversitesi",
            "Bilgisayar Mühendisliği",
            ["Python", "SQL"],
            "",
            Cv);

        Assert.DoesNotContain("\n\n", goal);
        Assert.Contains("Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim.", goal);
        Assert.Contains("Python ve SQL alanlarında çalışmaktayım.", goal);
        Assert.Contains("Rulman titreşim verisi üzerinde bitirme projesi yaptım.", goal);
    }

    [Fact]
    public void Intro_on_the_same_line_as_its_heading_is_copied_as_written()
    {
        const string cv = """
            Ayşe Yılmaz
            Ahmet Yesevi Mah. Pendik/İstanbul
            Hakkımda: Oyun geliştirme ve üç boyutlu modelleme ile ilgileniyorum. Takım çalışmalarında yer alıyorum.
            Eğitim
            İstanbul Gedik Üniversitesi Bilgisayar Mühendisliği
            Beceriler: Unreal Engine, C#
            Proje: Bir oyun sahnesi tasarladım.
            """;

        var goal = StudentVoice.Intro(
            "İstanbul Gedik Üniversitesi",
            "Bilgisayar Mühendisliği",
            ["Unreal Engine", "C#"],
            "",
            cv);

        Assert.Contains("Oyun geliştirme ve üç boyutlu modelleme ile ilgileniyorum.", goal);
        Assert.DoesNotContain("Ahmet Yesevi", goal);
        Assert.DoesNotContain("Pendik", goal);
        Assert.Contains("Bir oyun sahnesi tasarladım.", goal);
        Assert.InRange(goal.Split('.', StringSplitOptions.RemoveEmptyEntries).Length, 2, 8);
    }

    [Fact]
    public void Wrapped_intro_lines_are_joined_back_into_the_paragraph()
    {
        const string cv = """
            Tanıtım

            Oyun geliştirme

            ve üç boyutlu

            modelleme ile ilgileniyorum.

            Eğitim
            Gedik Üniversitesi Bilgisayar Mühendisliği
            Proje: Bir oyun sahnesi tasarladım.
            """;

        var goal = StudentVoice.Intro("Gedik Üniversitesi", "Bilgisayar Mühendisliği", ["Python"], "", cv);

        Assert.Contains("Oyun geliştirme ve üç boyutlu modelleme ile ilgileniyorum.", goal);
        Assert.Contains("Bir oyun sahnesi tasarladım.", goal);
        Assert.InRange(goal.Split('.', StringSplitOptions.RemoveEmptyEntries).Length, 2, 8);
    }

    [Fact]
    public void Address_sentence_in_the_intro_block_is_left_out()
    {
        const string cv = """
            Hakkımda
            Ahmet Yesevi Mah. Pendik/İstanbul. Oyun geliştirme ve üç boyutlu modelleme ile ilgileniyorum.
            Eğitim
            Gedik Üniversitesi Bilgisayar Mühendisliği
            Proje: Bir oyun sahnesi tasarladım.
            """;

        var goal = StudentVoice.Intro("Gedik Üniversitesi", "Bilgisayar Mühendisliği", ["Python"], "", cv);

        Assert.Contains("Oyun geliştirme ve üç boyutlu modelleme ile ilgileniyorum.", goal);
        Assert.DoesNotContain("Ahmet Yesevi", goal);
        Assert.DoesNotContain("Pendik", goal);
        Assert.InRange(goal.Split('.', StringSplitOptions.RemoveEmptyEntries).Length, 2, 8);
    }

    [Fact]
    public void Two_column_cv_copies_the_intro_even_when_the_heading_comes_later()
    {
        const string cv = """
            Unreal Engine
            C#
            Diller
            İstanbul Gedik Üniversitesi Bilgisayar
            Mühendisliği 3. sınıf öğrencisiyim.
            3.59/4.00 ortalamamla akademik
            başarımı projelerle birlikte
            sürdürüyorum. Unreal Engine
            üzerinde oyun geliştirmeye
            odaklanıyorum.
            OrnekOyun: Unreal Engine ile geliştirilmiş bir simülasyon
            Projeler
            Hakkımda
            Örnek Mah. Pendik/İstanbul
            ornek@example.com
            Eğitim
            Gedik Üniversitesi
            Unreal Engine kullanılarak geliştirilen bir oyundur. Proje kapsamında mekanikler üzerine odaklanılmıştır.
            """;

        var goal = StudentVoice.FromDocument(cv, "İstanbul Gedik Üniversitesi", "Bilgisayar Mühendisliği", ["Unreal Engine", "C#"]);

        Assert.StartsWith("İstanbul Gedik Üniversitesi Bilgisayar Mühendisliği 3. sınıf öğrencisiyim.", goal);
        Assert.Contains("başarımı projelerle birlikte sürdürüyorum.", goal);
        Assert.DoesNotContain("Örnek Mah", goal);
        Assert.DoesNotContain("Pendik", goal);
        Assert.DoesNotContain("ornek@example.com", goal);
        Assert.DoesNotContain("odaklanılmıştır", goal);
        Assert.DoesNotContain("OrnekOyun", goal);
        Assert.DoesNotContain("\n\n", goal);
        Assert.True(goal.Length < 1200);
    }

    [Fact]
    public void Copied_intro_is_kept_only_when_it_is_actually_in_the_cv()
    {
        const string written = "Üniversitede oyun motorları üzerine üretim yapıyor ve sahneler kuruyorum.";
        var cv = "Ayşe Yılmaz\n" + written + "\nBeceriler: Python\nProje: Bir oyun sahnesi tasarladım.";

        var goal = StudentVoice.Intro("Gedik Üniversitesi", "Bilgisayar Mühendisliği", ["Python"], written, cv);
        Assert.Contains(written, goal);
        Assert.DoesNotContain("\n\n", goal);
        Assert.InRange(goal.Split('.', StringSplitOptions.RemoveEmptyEntries).Length, 2, 8);

        var invented = StudentVoice.Intro(
            "Gedik Üniversitesi",
            "Bilgisayar Mühendisliği",
            ["Python"],
            "Roket tasarımı üzerine on yıl çalıştım ve uçuş yazılımı geliştirdim.",
            cv);
        Assert.DoesNotContain("Roket", invented);
    }

    [Fact]
    public void Raw_pdf_without_text_keeps_a_first_person_sentence()
    {
        const string spoken = "Veri analizi alanında çalışmaktayım ve bitirme projemi sürdürüyorum.";
        var goal = StudentVoice.Intro("", "", ["Python"], spoken, cvText: null);
        Assert.Equal(spoken, goal);
    }

    [Fact]
    public void Links_extract_contact_email_upgrade_http_and_read_extra_hyperlinks()
    {
        var pick = CvLinks.From(
            "GitHub: http://github.com/ornek-kisi\nLinkedIn: https://linkedin.com/\nE-posta: Ornek.Ogrenci@gmail.com",
            ["mailto:etiket@uni.edu.tr", "https://www.linkedin.com/in/ornek-kisi"]);

        Assert.Equal("etiket@uni.edu.tr", pick.ContactEmail);
        Assert.Equal("https://github.com/ornek-kisi", pick.GithubUrl);
        Assert.Contains("https://www.linkedin.com/in/ornek-kisi", pick.OtherLinks);
        Assert.DoesNotContain("https://linkedin.com/", pick.OtherLinks);
    }

    [Fact]
    public void Local_extractor_fills_email_github_education_skills_city_and_intro()
    {
        const string sampleCv = """
            Şükrü Fındık
            İstanbul Gedik Üniversitesi - Bilgisayar Mühendisliği
            Lisans Öğrencisi · Kadıköy / İstanbul
            E-posta: sukru.ornek@gmail.com
            GitHub: github.com/sukryfnd
            LinkedIn: linkedin.com/in/sukryfnd
            Beceriler: Python, C#, ASP.NET Core, SQL, Docker, React
            Proje: Doğal dil işleme kullanarak metin sınıflandırma uygulaması geliştirdim.
            """;

        var extracted = CvExtractor.Extract(sampleCv);

        Assert.Equal("Şükrü Fındık", extracted.FullName);
        Assert.Equal("sukru.ornek@gmail.com", extracted.ContactEmail);
        Assert.Equal("https://github.com/sukryfnd", extracted.GithubUrl);
        Assert.Contains("https://linkedin.com/in/sukryfnd", extracted.OtherLinks);
        Assert.Equal("İstanbul Gedik Üniversitesi", extracted.University);
        Assert.NotNull(extracted.DepartmentId);
        Assert.Equal("İstanbul", extracted.City);
        Assert.Equal(Asisteer.Data.Stage.Undergraduate, extracted.Stage);
        Assert.Equal(Asisteer.Data.StudyStatus.Student, extracted.Status);
        Assert.Contains("Python", extracted.Skills);
        Assert.Contains("C#", extracted.Skills);
        Assert.Contains("ASP.NET Core", extracted.Skills);
        Assert.Contains("React", extracted.Skills);
        Assert.DoesNotContain("C", extracted.Skills);
        Assert.DoesNotContain("R", extracted.Skills);
        Assert.True(extracted.Goal.Length >= 20);
    }

    [Fact]
    public void Local_extractor_does_not_take_a_skill_as_the_name_or_a_city_as_the_university()
    {
        const string cv = """
            Unreal Engine
            C, C#, C++
            Modelleme
            Işıklandırma
            Animasyon
            Blender
            ASP.NET Core - Backend
            React.js - Frontend
            İstanbul Gedik Üniversitesi Bilgisayar Mühendisliği
            Berkay Güney
            """;

        var extracted = CvExtractor.Extract(cv);

        Assert.Equal("Berkay Güney", extracted.FullName);
        Assert.Equal("İstanbul Gedik Üniversitesi", extracted.University);
        Assert.NotEqual("Işık Üniversitesi", extracted.University);
        Assert.NotEqual("İstanbul Üniversitesi", extracted.University);
    }
}

public class StudentVoiceGroundingTests
{
    private const string Cv = "Gedik Üniversitesi Bilgisayar Mühendisliği. Python, SQL. Rulman titreşim verisi üzerinde bitirme projesi. Makine öğrenmesi dersleri.";

    [Fact]
    public void Aspiration_with_mostly_cv_words_is_kept()
    {
        Assert.True(StudentVoice.Grounded("Makine öğrenmesi ve titreşim verisi analizi üzerine çalışmak istiyorum.", Cv));
    }

    [Fact]
    public void Experience_claim_with_new_word_is_still_rejected()
    {
        Assert.False(StudentVoice.Grounded("Titreşim verisi analizi üzerine staj yaptım.", Cv));
    }

    [Fact]
    public void Aspiration_with_invented_company_or_number_is_rejected()
    {
        Assert.False(StudentVoice.Grounded("Makine öğrenmesi üzerine Google ekibinde çalışmak istiyorum.", Cv));
        Assert.False(StudentVoice.Grounded("Makine öğrenmesi üzerine 5 yıl çalışmak istiyorum.", Cv));
    }
}

public class LocalStatusTests
{
    [Fact]
    public void High_school_graduate_who_studies_now_is_student()
    {
        var x = CvExtractor.Extract("Ayşe Yılmaz\nAnadolu Lisesi mezunu\nEge Üniversitesi Bilgisayar Mühendisliği lisans öğrencisiyim.");
        Assert.Equal(Asisteer.Data.StudyStatus.Student, x.Status);
    }

    [Fact]
    public void University_graduate_is_graduate()
    {
        var x = CvExtractor.Extract("Ayşe Yılmaz\nEge Üniversitesi Bilgisayar Mühendisliği mezunuyum.");
        Assert.Equal(Asisteer.Data.StudyStatus.Graduate, x.Status);
    }
}
