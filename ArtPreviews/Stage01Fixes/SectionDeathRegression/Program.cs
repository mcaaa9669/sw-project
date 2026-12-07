using System;
class Program {
 string limitedSection="1-6"; int sectionDeathLimit=10,sectionDeaths=4,deathCount=9;
 int displayedDeaths;
 void UpdateDeathDisplay(){displayedDeaths=sectionDeathLimit>0?sectionDeaths:deathCount;}
    public void SetSectionDeathLimit(string section, int limit)
    {
        bool enteringNewSection = limitedSection != section;
        limitedSection = section;
        sectionDeathLimit = limit;
        if (enteringNewSection)
        {
            sectionDeaths = 0;
            deathCount = 0;
        }
        UpdateDeathDisplay();
    }
 static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
 static void Main(){
  var x=new Program();x.SetSectionDeathLimit("1-7",0);
  Check(x.sectionDeaths==0&&x.deathCount==0&&x.displayedDeaths==0,"1-6 to 1-7 did not reset displayed deaths");
  x.deathCount=2;x.SetSectionDeathLimit("1-7",0);Check(x.deathCount==2&&x.displayedDeaths==2,"Same-section call erased deaths");
  x.SetSectionDeathLimit("1-8",4);Check(x.sectionDeaths==0&&x.deathCount==0&&x.displayedDeaths==0,"1-8 transition did not reset");
  x.sectionDeaths=3;x.deathCount=3;x.SetSectionDeathLimit("1-8",4);Check(x.sectionDeaths==3&&x.displayedDeaths==3,"Same limited section erased deaths");
  Console.WriteLine("PASS actual counter method: limited 1-6 to unlimited 1-7 displays zero; repeated same-section calls preserve deaths; 1-8 transition resets and its existing limit remains 4.");
 }
}
