#!/usr/bin/env ruby

require "rexml/document"

path = ARGV.fetch(0)
abort "No TRX file was produced at #{path}." unless File.file?(path)

begin
  document = REXML::Document.new(File.read(path))
rescue REXML::ParseException
  abort "Invalid TRX file at #{path}."
end

namespaces = { "t" => document.root&.namespace }
passed = REXML::XPath.first(document, "/t:TestRun/t:ResultSummary/t:Counters/@passed", namespaces)&.value
abort "Invalid passed counter in #{path}." unless passed&.match?(/\A[0-9]+\z/)
abort "No tests passed in #{path}." if passed.to_i.zero?
