using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace ClassLib.Model
{
    public partial class Task
    {
        //En partial class extends our already existing Task model class (which is also partial). Whenever we "reload our database with the EF Core Power Tool, our model classes in our Model folder gets overwritten. This means all methods, properties etc., we have custom-made in for instance, Task.cs are deleted.

        //By seperating our class into several partial class in different folders in our class library, we seperate auto-generated files (such as Task.cs) with the files we want to have full control of. While also keeping our business logic in our class library.


        //TODO INDEHOLDER DEN ALLE DE KORREKTE VALIDERINGER?!?!

        public void Validate()
        {
            
            //Tjekker om opgavens type er udfyldt.
            if(string.IsNullOrWhiteSpace(Type))
            {
                throw new ArgumentNullException("Opgavens type (beskrivelse) skal være udfyldt.", nameof(Type));
            }

            //Tjekker om opgavens type er under 255 tegn.
            if(Type.Length > 100)
            {
                throw new ArgumentException("Opgavens type (beskrivelse) må ikke overskride 255 tegn.", nameof(Type));
            }

            //TODO Er der yderligere forretningsregler for afdelings-id'er??
            //Tjekker Afdelings-id
            if(DepartmentId <= 0 )
            {
                throw new ArgumentException("Opgaven skal være tildelt et afdelings-id", nameof(DepartmentId));
            }

            if(Location.Address.Length <= 0)
            {
                throw new ArgumentException("Opgaven skal have tildelt en adresse.", nameof(Location.Address));
            }

            //TODO Hvilke af disse valideringer for postalcode skal jeg anvende?
            if (Location.PostalCode.Length <= 0 && Location.PostalCode.Length > 4)
            {
                throw new ArgumentOutOfRangeException("Postnummeret på opgavens adresse skal bestå af 4 tal.", nameof(Location.PostalCode));
            }

            if(!Regex.IsMatch(Location.PostalCode, @"^\d{4}$"))
            {
                throw new ArgumentException("Postnummeret på opgavens adresse skal bestå af 4 tal.", nameof(Location.PostalCode));
            }

            //Tjekker om en ogpave er knyttet til et projekt
            if (ProjectId <= 0)
            {
                throw new ArgumentException("Opgaven skal være knyttet til et eksisterende projekt", nameof(ProjectId));
            }

            //Tjekker om opgaven har fået tildelt en status
            if(StatusId <= 0)
            {
                throw new ArgumentException("Opgaven skal tildeles en status: Ikke startet, i gang eller afsluttet.", nameof(StatusId));
            }

            if(CreatorUserId <= 0)
            {
                throw new ArgumentOutOfRangeException("Opgaven skal have en gyldig bruger for at blive oprettet", nameof(CreatorUserId));
            }    


            if(StartDate == default)
            {
                throw new ArgumentException("Opgaven skal have en startdato.", nameof(StartDate));
            }

            //Kontrollerer om EndDate er sat til efter StartDate - såfremt en opgave har en EndDate!
            if(EndDate.HasValue && EndDate.Value < StartDate)
            {
                throw new ArgumentException("Hvis opgaven har en slutdato, skal slutdatoen ligge efter startdatoen.", nameof(EndDate));
            }


        }

        
    }
}
