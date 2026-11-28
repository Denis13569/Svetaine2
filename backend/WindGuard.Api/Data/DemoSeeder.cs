using Microsoft.EntityFrameworkCore;
using WindGuard.Api.Domain;

namespace WindGuard.Api.Data;

public static class DemoSeeder
{
    public static async Task SeedAsync(WindGuardDbContext db)
    {
        // Tik lokaliam demonstravimui. Neatnaujina jau užpildytos duomenų bazės.
        if (await db.Parks.AnyAsync()) return;

        var parkNames = new[] {
            ("Šilutės vėjo parkas", "Šilutės rajonas"),
            ("Pagėgių vėjo parkas", "Pagėgių savivaldybė"),
            ("Kretingos vėjo parkas", "Kretingos rajonas"),
            ("Telšių vėjo parkas", "Telšių rajonas"),
            ("Jurbarko vėjo parkas", "Jurbarko rajonas")
        };

        for (var p = 0; p < parkNames.Length; p++)
        {
            var (name, location) = parkNames[p];
            var park = new WindPark {
                Name = name, Location = location,
                Description = $"Demonstracinis vėjo jėgainių parkas: {location}.",
                Status = "active"
            };

            for (var t = 1; t <= 2; t++)
            {
                var turbine = new WindTurbine {
                    Name = $"WT-{p + 1:00}-{t:00}",
                    Manufacturer = t == 1 ? "Vestas" : "Siemens Gamesa",
                    Model = t == 1 ? "V126" : "SG 3.4-132",
                    RatedPowerKw = t == 1 ? 3450 : 3400,
                    Status = p == 0 && t == 2 ? "maintenance" : "operating"
                };

                turbine.Faults.Add(new FaultReport {
                    Title = t == 1 ? "Padidėjusi generatoriaus temperatūra" : "Aušinimo ventiliatoriaus vibracija",
                    Description = t == 1
                        ? "Patikros metu užfiksuota aukštesnė nei įprasta generatoriaus temperatūra."
                        : "Techninės priežiūros metu pastebėta padidėjusi aušinimo ventiliatoriaus vibracija.",
                    Priority = t == 1 ? "high" : "medium",
                    Status = t == 1 ? "new" : "in_progress"
                });
                turbine.Faults.Add(new FaultReport {
                    Title = t == 1 ? "Rotoriaus daviklio klaida" : "Valdymo pulto ryšio sutrikimas",
                    Description = t == 1
                        ? "Trumpalaikis rotoriaus padėties daviklio signalo dingimas."
                        : "Periodiškai nutrūksta ryšys tarp valdiklio ir operatoriaus pulto.",
                    Priority = "low",
                    Status = "resolved"
                });
                park.Turbines.Add(turbine);
            }

            db.Parks.Add(park);
        }
        await db.SaveChangesAsync();
    }
}
