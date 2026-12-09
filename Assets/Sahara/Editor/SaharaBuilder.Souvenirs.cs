using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PortesDeTunisie.Sahara.EditorTools
{
    /// <summary>La mémoire du Sahara : neuf souvenirs (fiches du carnet « sahara.souvenir.* ») et leurs conditions.</summary>
    public static partial class SaharaBuilder
    {
        static readonly (string fichier, string id, string titre, string condition, string texte)[] Souvenirs =
        {
            ("SOUV_SA_Erg", "sahara.souvenir.erg", "Le silence du Grand Erg", "erg",
                "Passé la porte, plus un bruit de ville : seulement le vent qui lisse le sable. Le Grand Erg oriental s'étend à perte de vue, des dunes comme une mer immobile, et le silence y a un poids."),
            ("SOUV_SA_Maison", "sahara.souvenir.maison", "La maison sous la terre", "sahara.visite.maison",
                "À Matmata, on ne bâtit pas : on creuse. Autour de la cour ronde, au fond du puits, les chambres taillées dans la terre gardent la fraîcheur l'été et la chaleur l'hiver."),
            ("SOUV_SA_Ksar", "sahara.souvenir.ksar", "Les greniers aux cent portes", "sahara.visite.ksar",
                "Ghorfa sur ghorfa, les voûtes du ksar s'empilent comme des alvéoles. Derrière chaque petite porte de bois, une famille gardait son grain et son huile à l'abri des pillards et des années sèches."),
            ("SOUV_SA_Oasis", "sahara.souvenir.oasis", "L'eau de la source", "sahara.visite.oasis",
                "Au milieu des dunes, l'eau affleure et les palmiers se pressent autour d'elle. Depuis toujours, les voyageurs s'y arrêtent pour boire, abreuver leurs bêtes et chercher l'ombre."),
            ("SOUV_SA_Dromadaires", "sahara.souvenir.dromadaires", "Les compagnons des caravanes", "dromadaires",
                "Ils lèvent à peine la tête à ton passage. Patients et sobres, les dromadaires ont porté pendant des siècles les hommes, l'eau et les marchandises à travers le désert."),
            ("SOUV_SA_Dunes", "sahara.souvenir.dunes", "La traversée des dunes", "sahara.visite.sommet",
                "Du sommet de la grande dune, l'erg se déploie en crêtes et en creux que le vent redessine sans cesse. On mesure le chemin parcouru, et celui qu'il reste à faire."),
            ("SOUV_SA_Signes", "sahara.souvenir.signes", "Le premier signe", "sahara.indice.1",
                "Une pierre trop lisse, une gravure minuscule : quelqu'un a laissé des signes pour qui saurait regarder. Le désert n'était pas vide ; il attendait d'être lu."),
            ("SOUV_SA_Quete", "sahara.souvenir.quete", "Sur la trace du trésor", "sahara.indice.4",
                "Quatre signes, quatre lieux : la maison creusée, le ksar, l'oasis, le sommet. Il ne reste qu'à descendre là où deux grandes dunes se rejoignent, à l'abri du vent."),
            ("SOUV_SA_Drapeau", "sahara.souvenir.drapeau", "Ce que le sable gardait", "tresor",
                "Dans le coffre, ni or ni pierres précieuses : un drapeau rouge et blanc, qui s'est déplié au vent du désert. Le voyageur l'a planté là où le sable l'avait gardé, et compris ce qu'était le trésor."),
        };

        static List<DiscoveryData> InstallerSouvenirs(GameObject systemes)
        {
            var liste = new List<DiscoveryData>();
            var comp = systemes.GetComponent<SaharaSouvenirs>();
            if (comp == null) comp = systemes.AddComponent<SaharaSouvenirs>();
            comp.souvenirs.Clear();
            foreach (var s in Souvenirs)
            {
                var d = Donnee(s.fichier, s.id, s.titre, "Souvenir du Sahara", "", s.texte, "");
                d.inscriptionIsFictional = false;
                liste.Add(d);
                comp.souvenirs.Add(new SaharaSouvenirs.Souvenir { data = d, condition = s.condition });
            }
            EditorUtility.SetDirty(comp);
            // le carnet du Sahara : Découvertes, Souvenirs, Objets précieux (plus d'onglets de la médina)
            var reg = systemes.GetComponent<JournalRegion>();
            if (reg == null) reg = systemes.AddComponent<JournalRegion>();
            reg.regionTitle = "LE SAHARA  ·  CHAPITRE III";
            reg.memoryCategory = "Souvenir du Sahara"; reg.memoryTabName = "Souvenirs"; reg.memoryTitle = "MÉMOIRE DU SAHARA";
            reg.memoryTotal = Souvenirs.Length;
            reg.discoveriesEmpty = "Vos découvertes apparaîtront ici.\nCherchez les signes gravés dans la maison creusée,\nle ksar, l'oasis et sur les dunes, puis appuyez sur [E].";
            reg.memoriesEmpty = "Vos souvenirs du désert apparaîtront ici, au fil du voyage :\nles lieux traversés, les rencontres, la quête du trésor.";
            reg.itemsEmpty = "Aucun objet précieux pour l'instant.";
            EditorUtility.SetDirty(reg);
            return liste;
        }
    }
}
