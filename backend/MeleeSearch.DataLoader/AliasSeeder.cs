using MeleeSearch.Data.Context;
using MeleeSearch.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace MeleeSearch.DataLoader;

public static class AliasSeeder
{
    public static async Task SeedAliasesAsync(MeleeSearchDbContext context)
    {
        // (term, replacement, aliasType)
        var commonAliases = new (string Term, string Replacement, string AliasType)[]
        {
            // --- Character aliases ---
            ("koopa", "bowser", "character"),
            ("falcon", "captainfalcon", "character"),
            ("cptfalcon", "captainfalcon", "character"),
            ("cf", "captainfalcon", "character"),
            ("cp", "captainfalcon", "character"),
            ("cpt", "captainfalcon", "character"),
            ("c.falcon", "captainfalcon", "character"),
            ("puff", "jigglypuff", "character"),
            ("jiggs", "jigglypuff", "character"),
            ("purin", "jigglypuff", "character"),
            ("rondoudou", "jigglypuff", "character"),
            ("pummeluff", "jigglypuff", "character"),
            ("doc", "drmario", "character"),
            ("drmario", "drmario", "character"),
            ("doctormario", "drmario", "character"),
            ("ics", "iceclimbers", "character"),
            ("icies", "iceclimbers", "character"),
            ("ic", "iceclimbers", "character"),
            ("gnw", "mrgame&watch", "character"),
            ("g&w", "mrgame&watch", "character"),
            ("gameandwatch", "mrgame&watch", "character"),
            ("mrgameandwatch", "mrgame&watch", "character"),
            ("game&watch", "mrgame&watch", "character"),
            ("gw", "mrgame&watch", "character"),
            ("ylink", "younglink", "character"),
            ("yl", "younglink", "character"),
            ("dk", "donkeykong", "character"),
            ("ganon", "ganondorf", "character"),
            ("dorf", "ganondorf", "character"),
            ("pika", "pikachu", "character"),
            ("princesspeach", "peach", "character"),
            ("princesszelda", "zelda", "character"),
            ("shiek", "sheik", "character"),

            // --- Move aliases (rewrite move portion of query to canonical move name) ---
            ("down air", "dair", "move"),
            ("up air", "uair", "move"),
            ("forward air", "fair", "move"),
            ("back air", "bair", "move"),
            ("neutral air", "nair", "move"),
            ("up tilt", "utilt", "move"),
            ("down tilt", "dtilt", "move"),
            ("forward tilt", "ftilt", "move"),
            ("up smash", "usmash", "move"),
            ("down smash", "dsmash", "move"),
            ("forward smash", "fsmash", "move"),
            ("command grab", "grab", "move"),
            ("up special", "upb", "move"),
            ("side special", "sideb", "move"),
            ("down special", "downb", "move"),
            ("neutral special", "neutralb", "move"),
            ("shine", "reflector", "move"),

            // --- Query aliases (general text substitutions applied to full query) ---
            ("waveshine", "wave shine", "query"),
            ("tipper", "fsmash", "query"),
            ("dd", "dash dance", "query"),
            ("pp", "perfect pivot", "query"),
            ("ledgedash", "ledge dash", "query"),
            ("edgeguard", "edge guard", "query"),
            ("edgehog", "edge hog", "query"),
            ("moonwalk", "moon walk", "query"),
            ("dr mario", "drmario", "query"),
        };

        var now = DateTime.UtcNow;
        var addedCount = 0;
        var updatedCount = 0;

        foreach (var (term, replacement, aliasType) in commonAliases)
        {
            var existingAlias = await context.Aliases
                .FirstOrDefaultAsync(a => a.Term.ToLower() == term.ToLower());

            if (existingAlias == null)
            {
                var alias = new Alias
                {
                    Term = term,
                    Replacement = replacement,
                    AliasType = aliasType,
                    CreatedAt = now,
                    UpdatedAt = now
                };
                context.Aliases.Add(alias);
                addedCount++;
            }
            else if (existingAlias.AliasType != aliasType || existingAlias.Replacement != replacement)
            {
                existingAlias.Replacement = replacement;
                existingAlias.AliasType = aliasType;
                existingAlias.UpdatedAt = now;
                updatedCount++;
            }
        }

        if (addedCount > 0 || updatedCount > 0)
        {
            await context.SaveChangesAsync();
            Console.WriteLine($"Added {addedCount} new aliases, updated {updatedCount} existing aliases");
        }
        else
        {
            Console.WriteLine("No alias changes needed");
        }
    }
}
