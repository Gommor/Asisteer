using System.Text.Json;
using System.Text.Json.Serialization;
using Asisteer.Data;
using Asisteer.Services;

namespace EslestirmeDegerlendirme;

/// <summary>Uydurma test kümesi: veri/profiller.json ve veri/ilanlar.json. Motor girdilerine çevrilir.</summary>
public sealed class TestSet
{
    public required List<(string Id, string Name, CandidateInput Input)> Profiles { get; init; }
    public required List<(string Id, string Title, ListingInput Input)> Listings { get; init; }

    private static readonly JsonSerializerOptions Opts = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static TestSet Load(string dir)
    {
        var profiles = JsonSerializer.Deserialize<List<ProfileJson>>(File.ReadAllText(Path.Combine(dir, "profiller.json")), Opts)!;
        var listings = JsonSerializer.Deserialize<List<ListingJson>>(File.ReadAllText(Path.Combine(dir, "ilanlar.json")), Opts)!;
        return new TestSet
        {
            Profiles = profiles.Select(p => (p.Id, p.FullName, p.ToInput())).ToList(),
            Listings = listings.Select(l => (l.Id, l.Title, l.ToInput())).ToList(),
        };
    }

    private sealed class ProfileJson
    {
        public string Id { get; set; } = "";
        public string FullName { get; set; } = "";
        public Stage Stage { get; set; }
        public StudyStatus Status { get; set; }
        public string Department { get; set; } = "";
        public string City { get; set; } = "";
        public bool CanRelocate { get; set; }
        public int HoursPerWeek { get; set; }
        public List<string> AcceptedModes { get; set; } = [];
        public List<string> Skills { get; set; } = [];
        public List<LanguageEntry> Languages { get; set; } = [];
        public string Goal { get; set; } = "";
        public string? Bio { get; set; }
        public List<EducationEntry> Education { get; set; } = [];
        public List<ExperienceEntry> Experience { get; set; } = [];
        public List<ProjectEntry> Projects { get; set; } = [];
        public List<CertificationEntry> Certifications { get; set; } = [];

        public CandidateInput ToInput() => new()
        {
            Stage = Stage,
            Status = Status,
            DepartmentId = Catalog.Departments.FirstOrDefault(d => d.Name == Department)?.Id,
            Department = Department,
            City = City,
            CanRelocate = CanRelocate,
            HoursPerWeek = HoursPerWeek,
            AcceptedModes = AcceptedModes.Aggregate(WorkModes.None, (acc, m) => acc | Enum.Parse<WorkModes>(m)),
            Skills = Skills,
            Languages = Languages,
            Goal = Goal,
            Bio = Bio,
            Education = Education,
            Experience = Experience,
            Projects = Projects,
            Certifications = Certifications,
        };
    }

    private sealed class ListingJson
    {
        public string Id { get; set; } = "";
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public List<string> CandidateLevels { get; set; } = [];
        public List<string> Departments { get; set; } = [];
        public List<ListingRequirement> Requirements { get; set; } = [];
        public int HoursPerWeek { get; set; }
        public int DurationWeeks { get; set; }
        public WorkMode WorkMode { get; set; }
        public List<ListingLocation> Locations { get; set; } = [];

        public ListingInput ToInput()
        {
            foreach (var d in Departments)
                if (Catalog.Departments.All(x => x.Name != d))
                    throw new InvalidOperationException($"{Id}: katalogda olmayan bölüm {d}");
            return new()
            {
                Title = Title,
                Description = Description,
                CandidateLevels = CandidateLevels,
                DepartmentIds = Catalog.Departments.Where(x => Departments.Contains(x.Name)).Select(x => x.Id).ToList(),
                DepartmentNames = Departments,
                Requirements = Requirements,
                HoursPerWeek = HoursPerWeek,
                DurationWeeks = DurationWeeks,
                WorkMode = WorkMode,
                Locations = Locations,
            };
        }
    }
}
