using Synapse;
using Xunit;
using System.IO.Compression;
using System.Text.Json;

public class LearningTests {
    readonly Card card=new("id","deck","Gas?","Carbon dioxide",Alternatives:"CO₂|CO2");
    [Theory]
    [InlineData("  carbon   dioxide ",true)]
    [InlineData("CO₂",true)]
    [InlineData("CO",false)]
    [InlineData("",false)]
    public void Grade(string input,bool expected)=>Assert.Equal(expected,Learning.Match(card,input));

    [Theory]
    [InlineData(1,10)]
    [InlineData(2,1440)]
    [InlineData(3,2880)]
    [InlineData(4,5760)]
    public void Schedule(int rating,int minutes){
        var t=DateTime.UtcNow;
        var a=Learning.Rate(card,rating,null,t);
        Assert.Equal(t.AddMinutes(minutes),a.Next);
        Assert.Equal(Math.Max(2,a.Days*2),Learning.Rate(card,3,a,t).Days);
    }
    [Fact] public void SparseEvidence(){
        var t=DateTime.UtcNow;
        var events=Enumerable.Range(0,10).Select(i=>new Attempt("x","d",t,"Written",true,0,"","",""));
        Assert.Equal(("Building evidence",1,1),Learning.Evidence(events,t));
    }
    [Fact] public void Durable(){
        var path=Directory.CreateTempSubdirectory();
        try{
            var store=new Store(path.FullName);
            var s=store.Load(); Assert.Empty(s.Decks); Assert.Empty(s.Cards);
            s.Decks.Add(new("My deck","","","deck")); var c=card; s.Cards.Add(c);
            s.History.Add(Learning.Rate(c,3,null,DateTime.UtcNow));
            s.Exams.Add(new(){Items=[c],Answers={{0,c.Back}},Flags=[0]});
            s.AI=new("http://localhost:8080/v1","private-model");
            for(int i=0;i<5;i++)store.Save(s);
            var read=new Store(path.FullName).Load();
            Assert.Equal(s.History,read.History);
            Assert.Equal(1,read.Exams.Single().Score);
            Assert.Contains(0,read.Exams.Single().Flags);
            var json=Store.Export(read);
            Assert.DoesNotContain("private-model",json);
            Assert.Equal(s.Cards.Count,Library.Read(json).Cards.Count);
        }finally{path.Delete(true);}
    }
    [Fact] public void RejectFutureSchema()=>Assert.Throws<InvalidDataException>(()=>Library.Read("{\"Version\":100}"));
    [Fact] public void SplitPreservesText(){
        string t=string.Concat(Enumerable.Repeat("Pandiwa.  Test 📚\n",300));
        Assert.Equal(t,string.Concat(Documents.Chunks(t,97)));
    }
    [Fact] public void Word(){
        var dir=Directory.CreateTempSubdirectory();
        try{
            var file=Path.Combine(dir.FullName,"test.docx");
            using(var zip=ZipFile.Open(file,ZipArchiveMode.Create)){
                using var w=new StreamWriter(zip.CreateEntry("word/document.xml").Open());
                w.Write("<document><p><t>Pang</t><t>halip</t></p></document>");
            }
            Assert.Equal("Panghalip",Documents.Extract(file,default).Trim());
        }finally{dir.Delete(true);}
    }
}

public class ProviderTests
{
    [Fact]
    public async Task StreamIgnoresReasoningAndCombinesText()
    {
        string Frame(object delta) => "data: "+ JsonSerializer.Serialize(new {choices = new[] { new {delta} }})+"\n\n";
        var data = Frame(new {reasoning_content="private"}) + Frame(new {content="Pag"}) + Frame(new {content="basa"}) + "data: [DONE]\n";
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(data));
        Assert.Equal("Pagbasa",await ChatWire.ReadEvents(stream,default));
    }
    [Fact]
    public async Task DropIncompleteReply()
    {
        using var stream = new MemoryStream();
        await Assert.ThrowsAsync<InvalidDataException>(()=> ChatWire.ReadEvents(stream, default));
    }
}
