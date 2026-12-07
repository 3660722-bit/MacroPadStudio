using System;
using System.Web.Script.Serialization;
using MacroPadStudio;

static class WebsiteTests {
 static void Main(){
  foreach(var address in new[]{"", "example.com", "file:///C:/Windows", "javascript:history.back()", "mailto:help@example.com", "https://"})
   if(StudioForm.WebsiteUri(address)!=null)throw new InvalidOperationException("Rejected URL scheme was accepted.");
  var url=StudioForm.WebsiteUri("  https://example.com/path?q=1  ");
  if(url==null||url.Host!="example.com"||url.Query!="?q=1"||StudioForm.WebsiteUri("http://localhost:8000/")==null)
   throw new InvalidOperationException("A valid web address was rejected.");
  var json=new JavaScriptSerializer();
  var profile=new LocalDrafts{Profile=1};
  profile.Websites["7"]=new WebsiteBinding{Url=url.AbsoluteUri,Trigger=104};
  var restored=json.Deserialize<LocalDrafts>(json.Serialize(profile));
  if(restored.Websites["7"].Url!=url.AbsoluteUri||restored.Websites["7"].Trigger!=104)
   throw new InvalidOperationException("Website binding did not round-trip.");
  Console.WriteLine("PASS website URL validation and per-profile persistence");
 }
}
