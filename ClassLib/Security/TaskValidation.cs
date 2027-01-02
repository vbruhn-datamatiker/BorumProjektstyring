using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace ClassLib.Model
{
    public partial class Task
    {
        //En partial class udvider vores allerede ekssiterende Task-model-klasse (som også er partial). Når vi fremadrettet reverse engineerer via EF Core på ny, vil vores model-klasser bliver overskrevet i vores Model-folder. Det betyder, at alle metoder, properties etc, som vi manuelt har skrevet, vil blive slettet. 

        // Ved at separere vores klasser i partial-klasser i forskellge foldere i vores Class Library, separerer vi autogenerede filer med de filer, vi vil have fuld kontrol over. Herme kan vi fastholde vores forretningslogikker og -regler uden konstant at genskrive dem. 
       

        //nameof() betyder, at hvis vi ændrer propertiens navn, vil vores kode selv opfange dette og automatisk opdaterer navnet på den. 

        public void Validate()
        {
            
            //Tjekker om opgavens type er udfyldt.
            if(string.IsNullOrWhiteSpace(Type))
            {
                throw new ArgumentException(nameof(Type), "Opgavens type (beskrivelse) skal være udfyldt.");
            }

            //Tjekker om opgavens type er under 100 tegn.
            if(Type.Length > 100)
            {
                throw new ArgumentException("Opgavens type (beskrivelse) må ikke overskride 100 tegn.", nameof(Type));
            }

            //TODO Er der yderligere forretningsregler for afdelings-id'er??
            //Tjekker Afdelings-id
            if(DepartmentId <= 0 )
            {
                throw new ArgumentException("Opgaven skal være tildelt et afdelings-id", nameof(DepartmentId));
            }

            if(string.IsNullOrWhiteSpace(Location.Address))
            {
                throw new ArgumentException("Opgaven skal have tildelt en adresse.", nameof(Location.Address));
            }

            if(!Regex.IsMatch(Location.Address, @"^\p{L}.*$"))
            {
                throw new ArgumentException("Opgavens adresse skal begynde med et bogstav.", nameof(Location.Address));
            }

           
            if(!Regex.IsMatch(Location.PostalCode, @"^[1-9][0-9]{3}$"))
            {
                throw new ArgumentException("Postnummeret på opgavens adresse skal bestå af 4 tal og må ikke starte med 0.", nameof(Location.PostalCode));
            }

            //Tjekker om en ogpave er knyttet til et projekt
            if (ProjectId <= 0)
            {
                throw new ArgumentException("Opgaven skal være knyttet til et eksisterende projekt", nameof(ProjectId));
            }

            //Tjekker om opgaven har fået tildelt en status
            if(StatusId <= 0)
            {
                throw new ArgumentException(nameof(StatusId), "Opgaven skal tildeles en status: Ikke startet, i gang eller afsluttet.");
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
