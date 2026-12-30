// GPL-3.0. Private .NET runtime host for the merge worker.
#include <windows.h>
#include <filesystem>
#include <string>
#include <iostream>
namespace fs=std::filesystem;
using init_t=int(__stdcall*)(const char*,const char*,int,const char**,const char**,void**,unsigned*);
using run_t=int(__stdcall*)(void*,unsigned,int,const char**,const char*,unsigned*);
using stop_t=int(__stdcall*)(void*,unsigned);
int wmain(int argc,wchar_t**argv){
 if(argc!=4)return 10;
 SetConsoleOutputCP(CP_UTF8);
 auto exe=fs::absolute(argv[0]);
 auto rt=exe.parent_path()/L"runtime";
 auto dll=LoadLibraryExW((rt/L"coreclr.dll").c_str(),nullptr,LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR|LOAD_LIBRARY_SEARCH_SYSTEM32);
 if(!dll){std::cerr<<"Missing local .NET runtime\n";return 11;}
 auto init=(init_t)GetProcAddress(dll,"coreclr_initialize");
 auto run=(run_t)GetProcAddress(dll,"coreclr_execute_assembly");
 auto stop=(stop_t)GetProcAddress(dll,"coreclr_shutdown");
 if(!init||!run||!stop)return 12;
 std::string tpa;
 for(auto& f:fs::directory_iterator(rt)){
  auto n=f.path().filename().u8string();
  if(n.rfind("System.",0)==0||n.rfind("Microsoft.",0)==0||n=="netstandard.dll"||n=="mscorlib.dll")
   if(n!="System.IO.Compression.Native.dll") tpa+=f.path().u8string()+";";
 }
 auto base=rt.u8string(),native=base+";"+fs::path(argv[3]).u8string();
 const char* keys[]={"TRUSTED_PLATFORM_ASSEMBLIES","APP_PATHS","NATIVE_DLL_SEARCH_DIRECTORIES","APP_CONTEXT_BASE_DIRECTORY"};
 const char* values[]={tpa.c_str(),base.c_str(),native.c_str(),base.c_str()};
 void* engine=nullptr;unsigned id=0,rc=1;
 auto hr=init(exe.u8string().c_str(),"Hunter",4,keys,values,&engine,&id);
 if(hr<0){std::cerr<<"Runtime initialization failed "<<std::hex<<hr<<"\n";return 13;}
 auto a=fs::path(argv[1]).u8string(),b=fs::path(argv[2]).u8string(),c=fs::path(argv[3]).u8string();
 const char* args[]={a.c_str(),b.c_str(),c.c_str()};
 hr=run(engine,id,3,args,(rt/L"Hunter.Merge.dll").u8string().c_str(),&rc);
 stop(engine,id);
 if(hr<0){std::cerr<<"Runtime failed "<<std::hex<<hr<<"\n";return 14;}
 return (int)rc;
}
